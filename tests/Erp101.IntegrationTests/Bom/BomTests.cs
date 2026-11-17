using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Bom;

/// <summary>Spec 03 §7: scenarios 1–12 and rules B1–B11.</summary>
[Collection(ApiCollection.Name)]
public sealed class BomTests(ApiFactory factory)
{
    private static readonly Guid AtlProject = new("01970000-0000-7000-8005-000000000001");

    [Fact]
    public async Task Demo_seed_has_the_front_end_trees()
    {
        using var admin = await factory.AdminClientAsync();

        var tree = await TreeAsync(admin, AtlProject);
        var profile = NodeByCode(tree, "ATL-1.1.1");
        var nozzleValve = NodeByCode(tree, "ATL-2.2.3");
        var projects = await (await admin.GetAsync(U("/api/v1/projects?q=ATL-200"))).JsonAsync();
        var atl = projects.GetProperty("items")[0];

        Assert.Equal(27, tree.GetProperty("nodeCount").GetInt32());
        Assert.Equal(4, tree.GetProperty("levels").GetInt32());
        Assert.Equal("ATL-200", tree.GetProperty("nodes")[0].GetProperty("code").GetString());
        Assert.Equal("بروفيل القاعدة 80×80", profile.GetProperty("name").GetString());
        Assert.Equal(4m, profile.GetProperty("quantityPerEndProduct").GetDecimal());
        Assert.Equal("buy", nozzleValve.GetProperty("decision").GetString());
        Assert.Equal("pneumatic", nozzleValve.GetProperty("discipline").GetString());
        Assert.Equal(120m, nozzleValve.GetProperty("purchaseUnitPrice").GetDecimal());
        Assert.Equal(4, atl.GetProperty("levels").GetInt32());
        Assert.Equal(5, atl.GetProperty("mainComponents").GetInt32());
        Assert.Equal(tree.GetProperty("rootNodeId").GetGuid(), atl.GetProperty("rootNodeId").GetGuid());
    }

    [Fact]
    public async Task S1_a_new_project_comes_with_its_root_B1()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, prefix, _) = await CreateProjectAsync(admin);

        var tree = await TreeAsync(admin, projectId);
        var root = await (await admin.GetAsync(U($"/api/v1/nodes/{rootId}"))).JsonAsync();
        var project = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}"))).JsonAsync();

        Assert.Equal(1, tree.GetProperty("nodeCount").GetInt32());
        Assert.Equal(1, tree.GetProperty("levels").GetInt32());
        Assert.Equal($"{prefix}-100", root.GetProperty("code").GetString());
        Assert.Equal("مشروع شجرة", root.GetProperty("name").GetString());
        Assert.Equal("وصف المنتج النهائي", root.GetProperty("description").GetString());
        Assert.Equal("electrical", root.GetProperty("discipline").GetString());
        Assert.Equal("make", root.GetProperty("decision").GetString());
        Assert.Equal(0, root.GetProperty("level").GetInt32());
        Assert.Equal("المنتج النهائي", root.GetProperty("levelTitle").GetString());
        Assert.Equal(rootId, project.GetProperty("rootNodeId").GetGuid());
    }

    [Fact]
    public async Task S2_levels_and_quantity_per_end_product()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (a, _, _) = await AddAsync(admin, rootId, 2);
        var (b, _, _) = await AddAsync(admin, a, 3);
        var (c, _, _) = await AddAsync(admin, b, 4);

        var node = await (await admin.GetAsync(U($"/api/v1/nodes/{c}"))).JsonAsync();
        var tree = await TreeAsync(admin, projectId);

        Assert.Equal(3, node.GetProperty("level").GetInt32());
        Assert.Equal(24m, node.GetProperty("quantityPerEndProduct").GetDecimal());
        Assert.Equal([rootId, a, b, c], node.GetProperty("path").EnumerateArray().Select(p => p.GetProperty("id").GetGuid()));
        Assert.Equal(4, tree.GetProperty("levels").GetInt32());
        Assert.Equal([0, 1, 2, 3], tree.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("level").GetInt32()));
    }

    [Fact]
    public async Task S3_suggested_codes_and_the_first_free_number_after_a_delete_B5()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, prefix, _) = await CreateProjectAsync(admin);
        var (first, firstCode, _) = await AddAsync(admin, rootId);
        var (second, secondCode, secondETag) = await AddAsync(admin, rootId);
        var (_, thirdCode, _) = await AddAsync(admin, rootId);
        var (_, grandchildCode, _) = await AddAsync(admin, first);

        Assert.Equal($"{prefix}-1", firstCode);
        Assert.Equal($"{prefix}-2", secondCode);
        Assert.Equal($"{prefix}-3", thirdCode);
        Assert.Equal($"{prefix}-1.1", grandchildCode);

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{second}", secondETag);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        // "children + 1" would give -3 again (taken); the first free number is -2.
        var suggestion = await (await admin.GetAsync(U($"/api/v1/nodes/{rootId}/suggested-code"))).JsonAsync();
        Assert.Equal($"{prefix}-2", suggestion.GetProperty("code").GetString());
        Assert.Equal(1, suggestion.GetProperty("level").GetInt32());
        Assert.Equal("المكونات الرئيسية", suggestion.GetProperty("levelTitle").GetString());
    }

    [Fact]
    public async Task S4_component_codes_are_unique_across_projects_B4()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootA, _, _) = await CreateProjectAsync(admin);
        var (_, rootB, _, _) = await CreateProjectAsync(admin);
        var (_, code, _) = await AddAsync(admin, rootA);

        var duplicate = await AddChildAsync(admin, rootB, code);
        var projectWithANodeCode = await admin.PostAsJsonAsync(U("/api/v1/projects"), new
        {
            code, name = "x", customer = "x", programId = (Guid?)null, productionQuantity = 1, dueDate = "2027-01-01",
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("BomNode.CodeTaken", await duplicate.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Conflict, projectWithANodeCode.StatusCode);
    }

    [Fact]
    public async Task S5_deleting_a_component_takes_its_whole_subtree_B3()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (a, _, aETag) = await AddAsync(admin, rootId);
        var (b, _, _) = await AddAsync(admin, a);
        await AddAsync(admin, b);
        await AddAsync(admin, a);

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{a}", aETag);
        var body = await deleted.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(4, body.GetProperty("deletedCount").GetInt32());
        Assert.Equal(rootId, body.GetProperty("parentId").GetGuid());
        Assert.Equal(1, (await TreeAsync(admin, projectId)).GetProperty("nodeCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/nodes/{b}"))).StatusCode);
    }

    [Fact]
    public async Task S6_the_root_cannot_be_deleted_alone_B2()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var etag = await ETagOfAsync(admin, $"/api/v1/nodes/{rootId}");

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{rootId}", etag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, deleted.StatusCode);
        Assert.Equal("BomNode.RootNotDeletable", await deleted.ProblemCodeAsync());
    }

    [Fact]
    public async Task S7_deleting_a_planning_project_removes_its_tree_B11()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, projectETag) = await CreateProjectAsync(admin);
        var (child, _, _) = await AddAsync(admin, rootId);

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{projectId}", projectETag);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/nodes/{rootId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/nodes/{child}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/projects/{projectId}/tree"))).StatusCode);
    }

    [Fact]
    public async Task S8_bom_edit_and_bom_decide_are_separate()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (nodeId, code, _) = await AddAsync(admin, rootId);

        var (editRole, _) = await CreateRoleAsync(admin, Permissions.ProjectsView, Permissions.BomEdit);
        var (decideRole, _) = await CreateRoleAsync(admin, Permissions.ProjectsView, Permissions.BomDecide);
        var (_, editorEmail, _) = await CreateEmployeeAsync(admin, editRole);
        var (_, deciderEmail, _) = await CreateEmployeeAsync(admin, decideRole);
        using var editor = await factory.SignedInClientAsync(editorEmail, "First12345");
        using var decider = await factory.SignedInClientAsync(deciderEmail, "First12345");

        var etag = await ETagOfAsync(editor, $"/api/v1/nodes/{nodeId}");
        Assert.Equal(HttpStatusCode.OK, (await UpdateAsync(editor, nodeId, etag, code)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DecideAsync(editor, nodeId, etag, "buy")).StatusCode);

        etag = await ETagOfAsync(decider, $"/api/v1/nodes/{nodeId}");
        var decided = await DecideAsync(decider, nodeId, etag, "buy", 12.5m);
        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        Assert.Equal("buy", (await decided.JsonAsync()).GetProperty("decision").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await UpdateAsync(decider, nodeId, decided.Headers.ETag!, code)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddChildAsync(decider, rootId)).StatusCode);

        // Back to undecided.
        var undecided = await DecideAsync(decider, nodeId, decided.Headers.ETag!, null);
        Assert.Equal(JsonValueKind.Null, (await undecided.JsonAsync()).GetProperty("decision").ValueKind);
    }

    [Fact]
    public async Task S9_quantity_must_be_positive_and_the_owner_must_exist_B6_B7()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);

        var zero = await AddChildAsync(admin, rootId, quantity: 0);
        var unknownOwner = await AddChildAsync(admin, rootId, ownerId: Guid.CreateVersion7());

        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Contains("الكمية", (await zero.JsonAsync()).GetProperty("errors").GetProperty("quantity")[0].GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unknownOwner.StatusCode);
        Assert.Equal("BomNode.OwnerNotFound", await unknownOwner.ProblemCodeAsync());
    }

    [Fact]
    public async Task S10_a_stale_etag_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (nodeId, code, etag) = await AddAsync(admin, rootId);

        var first = await UpdateAsync(admin, nodeId, etag, code, quantity: 2.5m);
        var stale = await UpdateAsync(admin, nodeId, etag, code, quantity: 3);
        var body = await first.JsonAsync();

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(2.5m, body.GetProperty("quantity").GetDecimal());
        Assert.Equal("m2", body.GetProperty("unit").GetString());
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
    }

    [Fact]
    public async Task S11_component_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (nodeId, code, etag) = await AddAsync(admin, rootId);
        var updated = await UpdateAsync(admin, nodeId, etag, code, quantity: 5);
        await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{nodeId}", updated.Headers.ETag!);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var actions = await db.Set<AuditLogEntry>()
            .Where(e => e.EntityId == nodeId && e.Entity == "bom.nodes")
            .Select(e => e.Action)
            .ToListAsync();
        var rootAudited = await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == rootId && e.Entity == "bom.nodes");

        Assert.Equal(3, actions.Count);
        Assert.True(rootAudited);
    }
}
