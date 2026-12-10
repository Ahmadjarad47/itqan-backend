using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using Erp101.IntegrationTests.Organization;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Spec 13 §8: scenarios 4 to 9 (configuration, serials, contracts, reservations and their protection).</summary>
[Collection(ApiCollection.Name)]
public sealed class ProductionOrdersTests(ApiFactory factory)
{
    private static readonly string[] Criteria = ["development"];

    /// <summary>
    /// A project with a camera (influencer, v1 and v2) and a mount (affected, v1 and v2) whose matrix is v1-v1 and v2-v2. Each version
    /// has its own stock card, with the stock given.
    /// </summary>
    private sealed record Setup(
        Guid ProjectId, string ProjectCode, Guid Camera, string CameraCode, Guid CameraV1, Guid CameraV2, Guid Mount, Guid MountV1, Guid MountV2,
        Guid CardV1, Guid CardV2);

    private static async Task<Guid> ClassifyAsync(HttpClient client, Guid id, string role)
    {
        var tag = await ETagOfAsync(client, $"/api/v1/nodes/{id}");
        var response = await SendAsync(client, HttpMethod.Put, $"/api/v1/nodes/{id}/classification", tag,
            new { variability = "variable", criteria = Criteria, note = "", influenceRole = role });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var versions = await (await client.GetAsync(U($"/api/v1/nodes/{id}/versions"))).JsonAsync();
        return versions[0].GetProperty("id").GetGuid();
    }

    private static async Task BindCardAsync(HttpClient client, Guid nodeId, Guid versionId, Guid materialId)
    {
        var versions = await (await client.GetAsync(U($"/api/v1/nodes/{nodeId}/versions"))).JsonAsync();
        var tag = new EntityTagHeaderValue($"\"{versions.EnumerateArray().Single(v => v.GetProperty("id").GetGuid() == versionId).GetProperty("version").GetUInt32()}\"");
        var response = await SendAsync(client, HttpMethod.Put, $"/api/v1/versions/{versionId}", tag, new { description = "", materialId, retired = false });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<Setup> SetupAsync(HttpClient admin, decimal stockV1, decimal stockV2)
    {
        var (projectId, rootId, prefix, _) = await CreateProjectAsync(admin);
        var (camera, cameraCode, _) = await AddAsync(admin, rootId);
        var (mount, mountCode, _) = await AddAsync(admin, rootId);
        var cameraV1 = await ClassifyAsync(admin, camera, "influencer");
        var mountV1 = await ClassifyAsync(admin, mount, "affected");
        var made = await admin.PostAsJsonAsync(U($"/api/v1/projects/{projectId}/impacts"), new
        {
            influencerNodeId = camera,
            affectedNodeId = mount,
            description = "الكاميرا بتحدد القاعدة",
            pairs = new[] { new { influencerVersionId = cameraV1, affectedVersionId = mountV1 } },
        });
        Assert.Equal(HttpStatusCode.Created, made.StatusCode);

        var cameraV2 = (await (await admin.PostAsJsonAsync(U($"/api/v1/nodes/{camera}/versions"), new
        {
            description = "v2",
            compatibility = new[] { new { nodeId = mount, versionIds = new[] { mountV1 } } },
        })).JsonAsync()).GetProperty("id").GetGuid();
        var mountV2 = (await (await admin.PostAsJsonAsync(U($"/api/v1/nodes/{mount}/versions"), new
        {
            description = "v2",
            compatibility = new[] { new { nodeId = camera, versionIds = new[] { cameraV2 } } },
        })).JsonAsync()).GetProperty("id").GetGuid();

        // Now the matrix is v1-v1, v2-v1 and v2-v2. Remove v2-v1 so that camera v2 allows only mount v2.
        var impacts = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}/impacts"))).JsonAsync();
        var impactId = impacts[0].GetProperty("id").GetGuid();
        var tag = await ETagOfAsync(admin, $"/api/v1/impacts/{impactId}/compatibility");
        var matrix = await SendAsync(admin, HttpMethod.Put, $"/api/v1/impacts/{impactId}/compatibility", tag, new
        {
            pairs = new[]
            {
                new { influencerVersionId = cameraV1, affectedVersionId = mountV1 },
                new { influencerVersionId = cameraV2, affectedVersionId = mountV2 },
            },
        });
        Assert.Equal(HttpStatusCode.OK, matrix.StatusCode);

        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (cardV1, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], stockV1, 5m));
        var (cardV2, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], stockV2, 5m));
        await BindCardAsync(admin, camera, cameraV1, cardV1);
        await BindCardAsync(admin, camera, cameraV2, cardV2);

        // Spec 19, T9: contracts are signed on production copies, so the scenarios run on a copy of the template just built.
        var (copyId, copyCode, copyPrefix, _) = await ProductionCopyApi.CopiedAsync(admin, projectId);
        var copyCamera = await ProductionCopyApi.NodeIdByCodeAsync(admin, copyId, cameraCode.Replace(prefix, copyPrefix, StringComparison.Ordinal));
        var copyMount = await ProductionCopyApi.NodeIdByCodeAsync(admin, copyId, mountCode.Replace(prefix, copyPrefix, StringComparison.Ordinal));
        var cameraVersions = await ProductionCopyApi.VersionsAsync(admin, copyCamera);
        var mountVersions = await ProductionCopyApi.VersionsAsync(admin, copyMount);
        return new Setup(
            copyId, copyCode, copyCamera, cameraCode.Replace(prefix, copyPrefix, StringComparison.Ordinal),
            cameraVersions[0].GetProperty("id").GetGuid(), cameraVersions[1].GetProperty("id").GetGuid(),
            copyMount, mountVersions[0].GetProperty("id").GetGuid(), mountVersions[1].GetProperty("id").GetGuid(), cardV1, cardV2);
    }

    private static object[] Pick(Setup s, Guid cameraVersion, Guid? mountVersion = null) =>
        mountVersion is { } mv
            ? [new { nodeId = s.Camera, versionId = cameraVersion }, new { nodeId = s.Mount, versionId = mv }]
            : [new { nodeId = s.Camera, versionId = cameraVersion }];

    private static Task<HttpResponseMessage> OrderAsync(HttpClient client, Setup s, object[] selections, int quantity) =>
        client.PostAsJsonAsync(U($"/api/v1/projects/{s.ProjectId}/production-orders"), new
        {
            selections,
            quantity,
            name = "تهيئة اختبار",
            contractRef = "CT-2027-01",
            contractDate = "2027-01-15",
        });

    private static async Task<HttpResponseMessage> PostWithTagAsync(HttpClient client, string path, object? body = null)
    {
        var tag = await ETagOfAsync(client, path[..path.LastIndexOf('/')]);
        return await SendAsync(client, HttpMethod.Post, path, tag, body ?? new { });
    }

    [Fact]
    public async Task C10_the_preview_picks_the_affected_version_by_itself_when_only_one_fits()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);

        var none = await (await admin.PostAsJsonAsync(U($"/api/v1/projects/{s.ProjectId}/configurations/resolve"), new { selections = Array.Empty<object>(), quantity = 1 })).JsonAsync();
        var camera = none.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("nodeId").GetGuid() == s.Camera);
        var mount = none.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("nodeId").GetGuid() == s.Mount);
        Assert.Equal("choose", camera.GetProperty("status").GetString());
        Assert.Equal(s.CameraV1, camera.GetProperty("suggestedVersionId").GetGuid()); // spec 19, K2: the current version (v1 from the start) over the newest (C11)
        Assert.Equal("waiting", mount.GetProperty("status").GetString());
        Assert.False(none.GetProperty("complete").GetBoolean());

        var picked = await (await admin.PostAsJsonAsync(U($"/api/v1/projects/{s.ProjectId}/configurations/resolve"), new { selections = Pick(s, s.CameraV2), quantity = 2 })).JsonAsync();
        var autoMount = picked.GetProperty("components").EnumerateArray().Single(c => c.GetProperty("nodeId").GetGuid() == s.Mount);
        Assert.Equal("selected", autoMount.GetProperty("status").GetString());
        Assert.Equal(s.MountV2, autoMount.GetProperty("selectedVersionId").GetGuid());
        Assert.True(autoMount.GetProperty("automatic").GetBoolean());
        Assert.True(picked.GetProperty("complete").GetBoolean());
        var requirement = picked.GetProperty("requirements").EnumerateArray().Single(r => r.GetProperty("materialId").GetGuid() == s.CardV2);
        Assert.Equal(2m, requirement.GetProperty("required").GetDecimal());
        Assert.Equal(0m, requirement.GetProperty("missing").GetDecimal());
    }

    [Fact]
    public async Task C12_an_incomplete_or_incompatible_selection_is_refused_by_the_server()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);

        var incomplete = await OrderAsync(admin, s, [], 1);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incomplete.StatusCode);
        Assert.Equal("Production.ConfigurationIncomplete", await incomplete.ProblemCodeAsync());

        var incompatible = await OrderAsync(admin, s, Pick(s, s.CameraV2, s.MountV1), 1);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, incompatible.StatusCode);
        Assert.Equal("Production.Incompatible", await incompatible.ProblemCodeAsync());
    }

    [Fact]
    public async Task C17_a_contract_makes_an_order_holds_the_materials_and_reuses_the_model_for_the_same_configuration()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);

        var created = await OrderAsync(admin, s, Pick(s, s.CameraV2), 3);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var order = await created.JsonAsync();
        Assert.Equal("reserved", order.GetProperty("status").GetString());
        Assert.StartsWith("WO-", order.GetProperty("number").GetString(), StringComparison.Ordinal);
        var reservation = order.GetProperty("reservations").EnumerateArray().Single(r => r.GetProperty("materialId").GetGuid() == s.CardV2);
        Assert.Equal(3m, reservation.GetProperty("reserved").GetDecimal());
        Assert.Equal(0, order.GetProperty("shortages").GetArrayLength());

        var card = await MaterialBodyAsync(admin, s.CardV2);
        Assert.Equal(10m, card.GetProperty("stock").GetDecimal());
        Assert.Equal(3m, card.GetProperty("reserved").GetDecimal());
        Assert.Equal(7m, card.GetProperty("available").GetDecimal());

        var second = await OrderAsync(admin, s, Pick(s, s.CameraV2, s.MountV2), 1); // the same configuration with the mount named
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(order.GetProperty("modelId").GetGuid(), (await second.JsonAsync()).GetProperty("modelId").GetGuid()); // C13
        Assert.Equal(4m, (await MaterialBodyAsync(admin, s.CardV2)).GetProperty("reserved").GetDecimal());
    }

    [Fact]
    public async Task C19_C20_a_shortage_does_not_stop_the_order_but_the_move_to_production_needs_an_acknowledgement()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 1);

        var created = await OrderAsync(admin, s, Pick(s, s.CameraV2), 3);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var order = await created.JsonAsync();
        var id = order.GetProperty("id").GetGuid();
        var shortage = order.GetProperty("shortages").EnumerateArray().Single();
        Assert.Equal(2m, shortage.GetProperty("missing").GetDecimal());
        Assert.Equal(1m, shortage.GetProperty("reserved").GetDecimal());

        var refused = await PostWithTagAsync(admin, $"/api/v1/production-orders/{id}/start", new { acknowledgeShortage = false });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("Production.ShortageNotAcknowledged", await refused.ProblemCodeAsync());

        var started = await PostWithTagAsync(admin, $"/api/v1/production-orders/{id}/start", new { acknowledgeShortage = true });
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var body = await started.JsonAsync();
        Assert.Equal("in-production", body.GetProperty("status").GetString());
        var serials = body.GetProperty("serials").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Equal([$"{s.ProjectCode}_1", $"{s.ProjectCode}_2", $"{s.ProjectCode}_3"], serials); // C15

        var again = await PostWithTagAsync(admin, $"/api/v1/production-orders/{id}/start", new { acknowledgeShortage = true });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode); // C25: once
        Assert.Equal("ProductionOrder.InvalidStatus", await again.ProblemCodeAsync());

        var units = await (await admin.GetAsync(U($"/api/v1/production/units?state=in-production&projectId={s.ProjectId}"))).JsonAsync();
        Assert.Equal(3, units.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task C15_C16_serials_run_across_the_projects_models_and_parts_carry_the_unit_number()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);

        var first = await (await OrderAsync(admin, s, Pick(s, s.CameraV2), 2)).JsonAsync();
        await PostWithTagAsync(admin, $"/api/v1/production-orders/{first.GetProperty("id").GetGuid()}/start");
        var other = await (await OrderAsync(admin, s, Pick(s, s.CameraV1), 2)).JsonAsync();
        var started = await (await PostWithTagAsync(admin, $"/api/v1/production-orders/{other.GetProperty("id").GetGuid()}/start")).JsonAsync();

        Assert.NotEqual(first.GetProperty("modelId").GetGuid(), other.GetProperty("modelId").GetGuid()); // another configuration is another model
        Assert.Equal([$"{s.ProjectCode}_3", $"{s.ProjectCode}_4"], started.GetProperty("serials").EnumerateArray().Select(x => x.GetString()));

        var units = await (await admin.GetAsync(U($"/api/v1/production/units?projectId={s.ProjectId}&pageSize=10"))).JsonAsync();
        var unit3 = units.GetProperty("items").EnumerateArray().Single(u => u.GetProperty("number").GetInt32() == 3);
        var parts = await (await admin.GetAsync(U($"/api/v1/serial-units/{unit3.GetProperty("id").GetGuid()}/items"))).JsonAsync();
        var camera = parts.GetProperty("parts").EnumerateArray().Single(p => p.GetProperty("code").GetString() == s.CameraCode);
        Assert.Equal($"{s.CameraCode}_v1_3", camera.GetProperty("partCode").GetString());

        var frozen = await (await admin.GetAsync(U($"/api/v1/models/{other.GetProperty("modelId").GetGuid()}/configuration"))).JsonAsync();
        var item = frozen.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("code").GetString() == s.CameraCode);
        Assert.Equal(1, item.GetProperty("versionNumber").GetInt32());
    }

    [Fact]
    public async Task C23_C24_held_stock_is_protected_from_plain_issues_but_an_issue_for_the_order_takes_it()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);
        var order = await (await OrderAsync(admin, s, Pick(s, s.CameraV2), 8)).JsonAsync();
        var orderId = order.GetProperty("id").GetGuid();

        var plain = await IssueAsync(admin, s.CardV2, null, null, 5); // 10 in stock, 8 held: only 2 are free
        Assert.Equal(HttpStatusCode.UnprocessableEntity, plain.StatusCode);
        Assert.Equal("Stock.Reserved", await plain.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, s.CardV2, null, null, 2)).StatusCode);

        var forOrder = await admin.PostAsJsonAsync(U("/api/v1/stock/issues"), new
        {
            materialId = s.CardV2, type = "issue", quantity = 5, date = Today, reference = "صرف للأمر", productionOrderId = orderId,
        });
        Assert.Equal(HttpStatusCode.OK, forOrder.StatusCode);

        var after = await (await admin.GetAsync(U($"/api/v1/production-orders/{orderId}"))).JsonAsync();
        var reservation = after.GetProperty("reservations").EnumerateArray().Single(r => r.GetProperty("materialId").GetGuid() == s.CardV2);
        Assert.Equal(5m, reservation.GetProperty("consumed").GetDecimal());
        Assert.Equal(3m, reservation.GetProperty("hold").GetDecimal());
        var card = await MaterialBodyAsync(admin, s.CardV2);
        Assert.Equal(3m, card.GetProperty("stock").GetDecimal());
        Assert.Equal(3m, card.GetProperty("reserved").GetDecimal());
    }

    [Fact]
    public async Task C26_cancelling_gives_the_hold_back_and_a_cancelled_order_blocks_nothing()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);
        var order = await (await OrderAsync(admin, s, Pick(s, s.CameraV2), 4)).JsonAsync();
        var orderId = order.GetProperty("id").GetGuid();

        var cancelled = await PostWithTagAsync(admin, $"/api/v1/production-orders/{orderId}/cancel");
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        Assert.Equal("cancelled", (await cancelled.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal(0m, (await MaterialBodyAsync(admin, s.CardV2)).GetProperty("reserved").GetDecimal());

        var twice = await PostWithTagAsync(admin, $"/api/v1/production-orders/{orderId}/cancel");
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
    }

    [Fact]
    public async Task C22_reserving_again_completes_the_missing_part_after_goods_arrive()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 1);
        var order = await (await OrderAsync(admin, s, Pick(s, s.CameraV2), 3)).JsonAsync();
        var orderId = order.GetProperty("id").GetGuid();
        Assert.Equal(1, order.GetProperty("shortages").GetArrayLength());

        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, s.CardV2, warehouse, shelves[0], 5, 5)).StatusCode);

        var again = await PostWithTagAsync(admin, $"/api/v1/production-orders/{orderId}/reserve");
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var body = await again.JsonAsync();
        Assert.Equal(0, body.GetProperty("shortages").GetArrayLength());
        Assert.Equal(3m, body.GetProperty("reservations")[0].GetProperty("reserved").GetDecimal());
    }

    [Fact]
    public async Task C27_a_card_with_a_hold_and_a_project_with_orders_cannot_be_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);
        await OrderAsync(admin, s, Pick(s, s.CameraV2), 2);

        var card = await admin.GetAsync(U($"/api/v1/materials/{s.CardV2}"));
        var cardDelete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/materials/{s.CardV2}", card.Headers.ETag);
        Assert.Equal(HttpStatusCode.Conflict, cardDelete.StatusCode);
        Assert.Equal("Material.Reserved", await cardDelete.ProblemCodeAsync());

        // A copy starts active; only a project in planning can be deleted (P6), so put it back in planning first.
        var planning = await ProgramsProjects.ProgramsProjectsApi.UpdateProjectAsync(
            admin, s.ProjectId, await ETagOfAsync(admin, $"/api/v1/projects/{s.ProjectId}"), programId: null);
        Assert.Equal(HttpStatusCode.OK, planning.StatusCode);
        var project = await admin.GetAsync(U($"/api/v1/projects/{s.ProjectId}"));
        var projectDelete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{s.ProjectId}", project.Headers.ETag);
        Assert.Equal(HttpStatusCode.Conflict, projectDelete.StatusCode);
        Assert.Equal("Project.HasOrders", await projectDelete.ProblemCodeAsync());
    }

    [Fact]
    public async Task C13_editing_the_tree_afterwards_does_not_change_the_frozen_configuration()
    {
        using var admin = await factory.AdminClientAsync();
        var s = await SetupAsync(admin, 10, 10);
        var order = await (await OrderAsync(admin, s, Pick(s, s.CameraV2), 1)).JsonAsync();
        var modelId = order.GetProperty("modelId").GetGuid();
        var before = (await (await admin.GetAsync(U($"/api/v1/models/{modelId}/configuration"))).JsonAsync()).GetProperty("items").GetArrayLength();

        var added = await AddAsync(admin, (await TreeAsync(admin, s.ProjectId)).GetProperty("rootNodeId").GetGuid());
        Assert.NotEqual(Guid.Empty, added.Id);

        var after = (await (await admin.GetAsync(U($"/api/v1/models/{modelId}/configuration"))).JsonAsync()).GetProperty("items").GetArrayLength();
        Assert.Equal(before, after);
        // The old version is used by this configuration, so it cannot be deleted (C3).
        var versions = await (await admin.GetAsync(U($"/api/v1/nodes/{s.Camera}/versions"))).JsonAsync();
        var v2 = versions.EnumerateArray().Single(v => v.GetProperty("id").GetGuid() == s.CameraV2);
        Assert.True(v2.GetProperty("used").GetBoolean());
        var delete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/versions/{s.CameraV2}", new EntityTagHeaderValue($"\"{v2.GetProperty("version").GetUInt32()}\""));
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        Assert.Equal("NodeVersion.InUse", await delete.ProblemCodeAsync());
    }
}
