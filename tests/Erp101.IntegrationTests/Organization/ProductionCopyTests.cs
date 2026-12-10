using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.ProgramsProjects;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Files.FoldersApi;
using static Erp101.IntegrationTests.Files.PicturesApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Organization.ProductionCopyApi;
using static Erp101.IntegrationTests.Production.ProductionApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Spec 19 §6: templates and production copies (T1 to T10).</summary>
[Collection(ApiCollection.Name)]
public sealed class ProductionCopyTests(ApiFactory factory)
{
    private static readonly string[] Criteria = ["development"];

    /// <summary>
    /// A template with: A (variable influencer, v1, v2 current, v3 retired) with a bought child A.1; B (variable affected, v1) related to A
    /// with a matrix; C (make) with a child C.1 that uses a material, a picture, a folder with a file and a two step route; a model, a
    /// purchase request and a task.
    /// </summary>
    private sealed record Template(
        Guid ProjectId, string Prefix, string Code, Guid Root, Guid A, string ACode, Guid ASub, string ASubCode, Guid B, string BCode,
        Guid C, string CCode, Guid CC, string CCCode, Guid Material, Guid[] AVersions, Guid BV1, byte[] Picture, byte[] FileBytes);

    private async Task<Template> BuildTemplateAsync(HttpClient admin)
    {
        var (projectId, root, prefix, _) = await CreateProjectAsync(admin);
        var (a, aCode, _) = await AddAsync(admin, root);
        var (aSub, aSubCode, _) = await AddAsync(admin, a);
        var (b, bCode, _) = await AddAsync(admin, root);
        var (c, cCode, _) = await AddAsync(admin, root);
        var (cc, ccCode, _) = await AddAsync(admin, c, quantity: 4);

        // Classification and versions.
        async Task<Guid> ClassifyAsync(Guid id, string role)
        {
            var response = await SendAsync(admin, HttpMethod.Put, $"/api/v1/nodes/{id}/classification", await ETagOfAsync(admin, $"/api/v1/nodes/{id}"),
                new { variability = "variable", criteria = Criteria, note = "ملاحظة", influenceRole = role });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await VersionsAsync(admin, id))[0].GetProperty("id").GetGuid();
        }

        var aV1 = await ClassifyAsync(a, "influencer");
        var bV1 = await ClassifyAsync(b, "affected");
        var impact = await admin.PostAsJsonAsync(U($"/api/v1/projects/{projectId}/impacts"), new
        {
            influencerNodeId = a,
            affectedNodeId = b,
            description = "A يحدد B",
            pairs = new[] { new { influencerVersionId = aV1, affectedVersionId = bV1 } },
        });
        Assert.Equal(HttpStatusCode.Created, impact.StatusCode);
        var compat = new[] { new { nodeId = b, versionIds = new[] { bV1 } } };
        var aV2 = (await (await admin.PostAsJsonAsync(U($"/api/v1/nodes/{a}/versions"), new { description = "v2 جديد", compatibility = compat })).JsonAsync()).GetProperty("id").GetGuid();
        var v3 = await (await admin.PostAsJsonAsync(U($"/api/v1/nodes/{a}/versions"), new { description = "v3 مسحوب", compatibility = compat })).JsonAsync();
        var v3Id = v3.GetProperty("id").GetGuid();
        var retired = await SendAsync(admin, HttpMethod.Put, $"/api/v1/versions/{v3Id}", new EntityTagHeaderValue($"\"{v3.GetProperty("version").GetUInt32()}\""),
            new { description = "v3 مسحوب", materialId = (Guid?)null, retired = true });
        Assert.Equal(HttpStatusCode.OK, retired.StatusCode);
        var current = await SendAsync(admin, HttpMethod.Put, $"/api/v1/nodes/{a}/current-version", await ETagOfAsync(admin, $"/api/v1/nodes/{a}"), new { versionId = aV2 });
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);

        // Decisions, material, make route.
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, aSub, await ETagOfAsync(admin, $"/api/v1/nodes/{aSub}"), "buy", 12.5m)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, c, await ETagOfAsync(admin, $"/api/v1/nodes/{c}"), "make")).StatusCode);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 5m));
        var materials = await SendAsync(admin, HttpMethod.Put, $"/api/v1/nodes/{cc}/materials", await ETagOfAsync(admin, $"/api/v1/nodes/{cc}"),
            new { materials = new[] { new { materialId = material, quantity = 2.5m } } });
        Assert.Equal(HttpStatusCode.OK, materials.StatusCode);

        var (op1, op1Tag, _) = await AddOpAsync(admin, c);
        var (op2, op2Tag, op2Body) = await AddOpAsync(admin, c);
        var inputs = await UpdateInputsAsync(admin, op2Body, op2Tag,
            new { kind = "component", refId = cc, quantity = 4 },
            new { kind = "operation", refId = op1, quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, inputs.StatusCode);
        var progress = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{op1}/progress", op1Tag, new
        {
            progressMode = "percent", progressPercent = 40, completedQuantity = 0, actualHours = 3, onTime = false, delayReason = "تأخر",
        });
        Assert.Equal(HttpStatusCode.OK, progress.StatusCode);

        // Picture, folder with a file, and rows that must not be copied.
        var picture = Png(1200, 9);
        Assert.Equal(HttpStatusCode.OK, (await PutImageAsync(admin, cc, await ETagOfAsync(admin, $"/api/v1/nodes/{cc}"), bytes: picture)).StatusCode);
        var (folder, _) = await FolderAsync(admin, c, "رسومات");
        var fileBytes = Bytes(700, 5);
        var uploaded = await UploadToFolderAsync(admin, c, "drawing.pdf", folder);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var (loose, _, _) = await UploadedAsync(admin, "bom-node", c, "note.pdf", fileBytes);
        Assert.NotEqual(Guid.Empty, loose);
        await ProgramsProjectsApi.CreateModelAsync(admin, projectId);
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        await CreateAsync(admin, OperationBody(op1, worker.Id, worker.DepartmentId));

        return new Template(
            projectId, prefix, $"{prefix}-100", root, a, aCode, aSub, aSubCode, b, bCode, c, cCode, cc, ccCode, material, [aV1, aV2, v3Id], bV1, picture, fileBytes);
    }

    private static string Remap(string code, Template t, string prefix) => code.Replace(t.Prefix, prefix, StringComparison.Ordinal);

    // ---- preview ----

    [Fact]
    public async Task Preview_counts_what_will_be_copied_and_names_the_colliding_codes_without_saving()
    {
        using var admin = await factory.AdminClientAsync();
        var t = await BuildTemplateAsync(admin);
        var prefix = NewPrefix();

        var preview = await admin.GetAsync(U($"/api/v1/projects/{t.ProjectId}/production-copy/preview?code={prefix}-100"));
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var body = await preview.JsonAsync();
        Assert.Equal(6, body.GetProperty("nodeCount").GetInt32()); // root, A, A.1, B, C, C.1
        Assert.Equal(2, body.GetProperty("variableCount").GetInt32());
        Assert.Equal(4, body.GetProperty("versionCount").GetInt32()); // A: v1 v2 v3, B: v1
        Assert.Equal(1, body.GetProperty("impactCount").GetInt32());
        Assert.Equal(3, body.GetProperty("fileCount").GetInt32()); // the picture and two files
        Assert.True(body.GetProperty("fileBytes").GetInt64() > 0);
        Assert.Equal(2, body.GetProperty("operationCount").GetInt32());
        Assert.Equal(prefix, body.GetProperty("prefix").GetString());
        Assert.Equal(0, body.GetProperty("conflicts").GetArrayLength());

        // The same prefix as the template: every code collides (and nothing is saved either way).
        var clash = await (await admin.GetAsync(U($"/api/v1/projects/{t.ProjectId}/production-copy/preview?code={t.Prefix}-200"))).JsonAsync();
        var conflicts = clash.GetProperty("conflicts").EnumerateArray().Select(c => c.GetString()).ToList();
        Assert.Contains(t.ASubCode, conflicts);
        Assert.Equal(0, (await (await admin.GetAsync(U($"/api/v1/projects?kind=production&q={prefix}"))).JsonAsync()).GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/projects/{Guid.NewGuid()}/production-copy/preview"))).StatusCode);
    }

    // ---- the copy ----

    [Fact]
    public async Task A_copy_is_independent_and_carries_everything_T4_and_nothing_of_T5()
    {
        using var admin = await factory.AdminClientAsync();
        var t = await BuildTemplateAsync(admin);
        var templateBefore = await ETagOfAsync(admin, $"/api/v1/projects/{t.ProjectId}");

        var prefix = NewPrefix();
        var code = $"{prefix}-100";
        var created = await CopyAsync(admin, t.ProjectId, code, "نسخة الإنتاج", 4, "2027-12-01");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.JsonAsync();
        var copyId = body.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/projects/{copyId}", created.Headers.Location?.OriginalString);
        Assert.NotNull(created.Headers.ETag);
        Assert.Equal(1, body.GetProperty("copyNumber").GetInt32());
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal(6, body.GetProperty("nodeCount").GetInt32());
        Assert.Equal(2, body.GetProperty("variableCount").GetInt32());
        Assert.Equal(4, body.GetProperty("versionCount").GetInt32());
        Assert.Equal(3, body.GetProperty("fileCount").GetInt32());
        Assert.Equal(2, body.GetProperty("operationCount").GetInt32());

        // The project: production, active, with the typed values and its origin.
        var project = await (await admin.GetAsync(U($"/api/v1/projects/{copyId}"))).JsonAsync();
        Assert.Equal("production", project.GetProperty("kind").GetString());
        Assert.Equal(t.ProjectId, project.GetProperty("sourceProjectId").GetGuid());
        Assert.Equal(t.Code, project.GetProperty("sourceCode").GetString());
        Assert.Equal(1, project.GetProperty("copyNumber").GetInt32());
        Assert.Equal("active", project.GetProperty("status").GetString());
        Assert.Equal("نسخة الإنتاج", project.GetProperty("name").GetString());
        Assert.Equal(4, project.GetProperty("productionQuantity").GetInt32());
        Assert.Equal("2027-12-01", project.GetProperty("dueDate").GetString());
        Assert.Equal("template", (await (await admin.GetAsync(U($"/api/v1/projects/{t.ProjectId}"))).JsonAsync()).GetProperty("kind").GetString());

        // Codes are remapped and unique; the tree has the same shape.
        var tree = await TreeAsync(admin, copyId);
        var codes = tree.GetProperty("nodes").EnumerateArray().Select(n => n.GetProperty("code").GetString()!).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(codes, c => Assert.StartsWith(prefix, c, StringComparison.Ordinal));
        var a = NodeByCode(tree, Remap(t.ACode, t, prefix));
        var aSub = NodeByCode(tree, Remap(t.ASubCode, t, prefix));
        Assert.Equal(a.GetProperty("id").GetGuid(), aSub.GetProperty("parentId").GetGuid());
        Assert.Equal("variable", a.GetProperty("variability").GetString());
        Assert.Equal(2, a.GetProperty("activeVersionCount").GetInt32());
        Assert.Equal($"{Remap(t.ACode, t, prefix)}_v2", a.GetProperty("currentVersionCode").GetString());

        // Fields of the component, custom values, decision and price.
        var aSubNode = await NodeAsync(admin, aSub.GetProperty("id").GetGuid());
        Assert.Equal("buy", aSubNode.GetProperty("decision").GetString());
        Assert.Equal(12.5m, aSubNode.GetProperty("purchaseUnitPrice").GetDecimal());
        var ccId = await NodeIdByCodeAsync(admin, copyId, Remap(t.CCCode, t, prefix));
        var cc = await NodeAsync(admin, ccId);
        Assert.Equal(4m, cc.GetProperty("quantity").GetDecimal());
        Assert.Equal(t.Material, cc.GetProperty("materials")[0].GetProperty("materialId").GetGuid());
        Assert.Equal(2.5m, cc.GetProperty("materials")[0].GetProperty("quantity").GetDecimal());

        // Versions: same numbers, retired flag, current; codes follow the new node code.
        var aId = a.GetProperty("id").GetGuid();
        var versions = await VersionsAsync(admin, aId);
        Assert.Equal([1, 2, 3], versions.EnumerateArray().Select(v => v.GetProperty("number").GetInt32()));
        Assert.Equal([false, false, true], versions.EnumerateArray().Select(v => v.GetProperty("retired").GetBoolean()));
        Assert.Equal($"{Remap(t.ACode, t, prefix)}_v2", versions[1].GetProperty("code").GetString());
        Assert.Equal([false, true, false], versions.EnumerateArray().Select(v => v.GetProperty("current").GetBoolean()));
        var aNode = await NodeAsync(admin, aId);
        Assert.Equal(versions[1].GetProperty("id").GetGuid(), aNode.GetProperty("currentVersionId").GetGuid());
        Assert.Equal($"{Remap(t.ACode, t, prefix)}_v2", aNode.GetProperty("currentVersionCode").GetString());
        Assert.Equal(2, aNode.GetProperty("activeVersionCount").GetInt32());
        Assert.NotEqual(t.AVersions[1], versions[1].GetProperty("id").GetGuid());

        // Impacts and the matrix map to the copied versions.
        var impacts = await (await admin.GetAsync(U($"/api/v1/projects/{copyId}/impacts"))).JsonAsync();
        Assert.Equal(1, impacts.GetArrayLength());
        var bId = (await NodeIdByCodeAsync(admin, copyId, Remap(t.BCode, t, prefix)));
        var bV1 = (await VersionsAsync(admin, bId))[0].GetProperty("id").GetGuid();
        var impactId = impacts[0].GetProperty("id").GetGuid();
        var matrix = await (await admin.GetAsync(U($"/api/v1/impacts/{impactId}/compatibility"))).JsonAsync();
        var pairs = matrix.GetProperty("pairs").EnumerateArray().Select(p => (p.GetProperty("influencerVersionId").GetGuid(), p.GetProperty("affectedVersionId").GetGuid())).ToList();
        Assert.Contains((versions[0].GetProperty("id").GetGuid(), bV1), pairs);
        Assert.Contains((versions[1].GetProperty("id").GetGuid(), bV1), pairs);
        Assert.DoesNotContain(pairs, p => p.Item1 == t.AVersions[0] || p.Item2 == t.BV1);

        // Files: folder, file bytes at new keys, and the picture.
        var cId = await NodeIdByCodeAsync(admin, copyId, Remap(t.CCode, t, prefix));
        var folders = await FoldersAsync(admin, cId);
        Assert.Equal("رسومات", folders[0].GetProperty("name").GetString());
        var folderId = folders[0].GetProperty("id").GetGuid();
        var inFolder = await FilesInAsync(admin, cId, folderId);
        Assert.Equal("drawing.pdf", inFolder[0].GetProperty("fileName").GetString());
        var loose = (await FilesInAsync(admin, cId)).EnumerateArray().Single(f => f.GetProperty("fileName").GetString() == "note.pdf");
        Assert.Equal(t.FileBytes, await admin.GetByteArrayAsync(U($"/api/v1/files/{loose.GetProperty("id").GetGuid()}/content")));
        var templateFile = (await FilesInAsync(admin, t.C)).EnumerateArray().Single(f => f.GetProperty("fileName").GetString() == "note.pdf");
        Assert.NotEqual(templateFile.GetProperty("id").GetGuid(), loose.GetProperty("id").GetGuid());
        Assert.NotEqual(JsonValueKind.Null, cc.GetProperty("imageId").ValueKind);
        Assert.Equal(t.Picture, await (await GetImageAsync(admin, ccId)).Content.ReadAsByteArrayAsync());

        // Route: copied plan with inputs mapped to the copies, no progress.
        var ops = (await (await admin.GetAsync(U($"/api/v1/nodes/{cId}/operations"))).JsonAsync()).GetProperty("operations");
        Assert.Equal(2, ops.GetArrayLength());
        Assert.All(ops.EnumerateArray(), o =>
        {
            Assert.Equal(0m, o.GetProperty("progressPercent").GetDecimal());
            Assert.Equal(0m, o.GetProperty("actualHours").GetDecimal());
            Assert.False(o.GetProperty("completed").GetBoolean());
            Assert.True(o.GetProperty("onTime").GetBoolean());
        });
        var second = ops[1];
        var inputs = second.GetProperty("inputs").EnumerateArray().ToList();
        Assert.Equal(2, inputs.Count);
        Assert.Equal(ccId, inputs.Single(i => i.GetProperty("kind").GetString() == "component").GetProperty("refId").GetGuid());
        Assert.Equal(ops[0].GetProperty("id").GetGuid(), inputs.Single(i => i.GetProperty("kind").GetString() == "operation").GetProperty("refId").GetGuid());

        // T5: models, tasks, purchase requests, orders are not copied; the template did have them.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.True(await db.ProjectModels.AnyAsync(m => m.ProjectId == t.ProjectId));
            Assert.False(await db.ProjectModels.AnyAsync(m => m.ProjectId == copyId));
            Assert.True(await db.Tasks.AnyAsync(x => x.ProjectId == t.ProjectId));
            Assert.False(await db.Tasks.AnyAsync(x => x.ProjectId == copyId));
            Assert.True(await db.PurchaseRequests.AnyAsync(p => p.ProjectId == t.ProjectId));
            Assert.False(await db.PurchaseRequests.AnyAsync(p => p.ProjectId == copyId));
            Assert.False(await db.ProductionOrders.AnyAsync(o => o.ProjectId == copyId));

            // T10: one audit entry per created project row.
            Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == copyId && e.Entity == "org.projects" && e.Action == AuditAction.Insert));
            Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == aId && e.Entity == "bom.nodes" && e.Action == AuditAction.Insert));
        }

        // T6: the template is untouched, and changing the copy does not reach it.
        Assert.Equal(templateBefore, await ETagOfAsync(admin, $"/api/v1/projects/{t.ProjectId}"));
        Assert.Equal(t.ACode, NodeByCode(await TreeAsync(admin, t.ProjectId), t.ACode).GetProperty("code").GetString());
        Assert.Equal(2, (await NodeAsync(admin, t.A)).GetProperty("activeVersionCount").GetInt32());

        // A second copy of the same template is number 2.
        var (secondId, _, _, secondBody) = await CopiedAsync(admin, t.ProjectId);
        Assert.Equal(2, secondBody.GetProperty("copyNumber").GetInt32());
        Assert.Equal(2, (await (await admin.GetAsync(U($"/api/v1/projects/{secondId}"))).JsonAsync()).GetProperty("copyNumber").GetInt32());
    }

    [Fact]
    public async Task The_copy_is_refused_when_it_cannot_be_made_and_saves_nothing()
    {
        using var admin = await factory.AdminClientAsync();
        var t = await BuildTemplateAsync(admin);
        var (copyId, _, _, _) = await CopiedAsync(admin, t.ProjectId);

        // A copy cannot be copied (T2).
        var again = await CopyAsync(admin, copyId, $"{NewPrefix()}-100");
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal("Project.NotTemplate", await again.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U($"/api/v1/projects/{copyId}/production-copy/preview?code=ZZ-1"))).StatusCode);

        // Taken project code (P2): 409; same prefix (T3): 400; unknown template: 404; bad body: 400.
        var taken = await CopyAsync(admin, t.ProjectId, t.Code);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal("Project.CodeTaken", await taken.ProblemCodeAsync());
        var samePrefix = await CopyAsync(admin, t.ProjectId, $"{t.Prefix}-200");
        Assert.Equal(HttpStatusCode.BadRequest, samePrefix.StatusCode);
        Assert.Equal("Project.InvalidCode", await samePrefix.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await CopyAsync(admin, Guid.NewGuid(), $"{NewPrefix()}-100")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CopyAsync(admin, t.ProjectId, "", quantity: 0)).StatusCode);

        // A component code the copy would give already exists in another project (B4): 409 with the codes, nothing saved.
        var (otherProject, otherRoot, otherPrefix, _) = await CreateProjectAsync(admin);
        var (_, otherChild, _) = await AddAsync(admin, otherRoot);
        var collide = await CopyAsync(admin, t.ProjectId, $"{otherPrefix}-900");
        Assert.Equal(HttpStatusCode.Conflict, collide.StatusCode);
        Assert.Equal("BomNode.CodesTaken", await collide.ProblemCodeAsync());
        Assert.Contains(otherChild, await collide.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(0, (await (await admin.GetAsync(U($"/api/v1/projects?kind=production&q={otherPrefix}-900"))).JsonAsync()).GetProperty("total").GetInt32());
        Assert.NotEqual(Guid.Empty, otherProject);
    }

    [Fact]
    public async Task With_the_store_down_the_copy_answers_503_and_saves_nothing()
    {
        using var admin = await factory.AdminClientAsync();
        var t = await BuildTemplateAsync(admin);
        var code = $"{NewPrefix()}-100";

        await using var broken = factory.WithWebHostBuilder(builder => builder.UseSetting("Storage:Endpoint", "http://127.0.0.1:1"));
        using var client = broken.CreateClient();
        var login = await client.PostAsJsonAsync(U("/api/v1/auth/login"), new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.JsonAsync()).GetProperty("accessToken").GetString());

        var refused = await CopyAsync(client, t.ProjectId, code);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        Assert.Equal("File.StorageUnavailable", await refused.ProblemCodeAsync());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Projects.IgnoreQueryFilters().AnyAsync(p => p.Code == code));
        var copyPrefix = code[..code.IndexOf('-', StringComparison.Ordinal)] + "-";
        Assert.False(await db.BomNodes.IgnoreQueryFilters().AnyAsync(n => n.Code.StartsWith(copyPrefix)));
    }

    [Fact]
    public async Task Preview_and_copy_need_the_projects_manage_permission_and_a_signed_in_user()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, _, _) = await CreateProjectAsync(admin);
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.Client.GetAsync(U($"/api/v1/projects/{projectId}/production-copy/preview"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CopyAsync(viewer.Client, projectId, $"{NewPrefix()}-100")).StatusCode);

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(U($"/api/v1/projects/{projectId}/production-copy/preview"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CopyAsync(anonymous, projectId, $"{NewPrefix()}-100")).StatusCode);
    }

    // ---- lists, delete, contracts ----

    [Fact]
    public async Task The_lists_split_templates_from_copies_and_deleting_the_template_only_clears_the_link_T6()
    {
        using var admin = await factory.AdminClientAsync();
        var (templateId, templateCode, templateTag) = await ProgramsProjectsApi.CreateProjectAsync(admin);
        var (copyId, copyCode, _, _) = await CopiedAsync(admin, templateId);

        var templates = await (await admin.GetAsync(U($"/api/v1/projects?q={templateCode}"))).JsonAsync();
        Assert.Equal(1, templates.GetProperty("total").GetInt32());
        Assert.Equal("template", templates.GetProperty("items")[0].GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, templates.GetProperty("items")[0].GetProperty("sourceProjectId").ValueKind);

        Assert.Equal(0, (await (await admin.GetAsync(U($"/api/v1/projects?kind=template&q={copyCode}"))).JsonAsync()).GetProperty("total").GetInt32());
        var copies = await (await admin.GetAsync(U($"/api/v1/projects?kind=production&q={copyCode}"))).JsonAsync();
        Assert.Equal(1, copies.GetProperty("total").GetInt32());
        var item = copies.GetProperty("items")[0];
        Assert.Equal(templateCode, item.GetProperty("sourceCode").GetString());
        Assert.Equal(templateId, item.GetProperty("sourceProjectId").GetGuid());
        Assert.Equal(1, item.GetProperty("copyNumber").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/projects?kind=nope"))).StatusCode);

        // The cards (the page's own list) follow the same split and carry the origin.
        var cards = await (await admin.GetAsync(U("/api/v1/projects/cards?kind=production&pageSize=200"))).JsonAsync();
        var card = cards.GetProperty("page").GetProperty("items").EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == copyId);
        Assert.Equal(templateCode, card.GetProperty("sourceCode").GetString());
        Assert.Equal(1, card.GetProperty("copyNumber").GetInt32());
        var templateCards = await (await admin.GetAsync(U("/api/v1/projects/cards?pageSize=200"))).JsonAsync();
        Assert.DoesNotContain(templateCards.GetProperty("page").GetProperty("items").EnumerateArray(), c => c.GetProperty("id").GetGuid() == copyId);

        // Deleting the (planning) template leaves the copy, which forgets where it came from.
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{templateId}", templateTag);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var after = await (await admin.GetAsync(U($"/api/v1/projects/{copyId}"))).JsonAsync();
        Assert.Equal(JsonValueKind.Null, after.GetProperty("sourceProjectId").ValueKind);
        Assert.Equal(JsonValueKind.Null, after.GetProperty("sourceCode").ValueKind);
        Assert.Equal("production", after.GetProperty("kind").GetString());
        Assert.Equal(1, after.GetProperty("copyNumber").GetInt32());
    }

    [Fact]
    public async Task A_contract_is_signed_on_a_copy_and_refused_on_a_template_T9()
    {
        using var admin = await factory.AdminClientAsync();
        var (templateId, _, _, _) = await CreateProjectAsync(admin);
        var (copyId, _, _, _) = await CopiedAsync(admin, templateId);
        var order = new { selections = Array.Empty<object>(), quantity = 1, name = "تهيئة", contractRef = "CT-1", contractDate = "2027-01-15" };

        var refused = await admin.PostAsJsonAsync(U($"/api/v1/projects/{templateId}/production-orders"), order);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("Contract.TemplateProject", await refused.ProblemCodeAsync());

        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(U($"/api/v1/projects/{copyId}/production-orders"), order)).StatusCode);
        // The configuration preview (resolve) is still available on a template.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync(U($"/api/v1/projects/{templateId}/configurations/resolve"), new { selections = Array.Empty<object>(), quantity = 1 })).StatusCode);
    }

    [Fact]
    public async Task New_projects_are_templates_T1()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, _, _) = await CreateProjectAsync(admin);
        var body = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}"))).JsonAsync();
        Assert.Equal("template", body.GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("sourceProjectId").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("copyNumber").ValueKind);
    }
}
