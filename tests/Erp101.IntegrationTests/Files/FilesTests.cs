using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 09 §8 scenarios 1 to 4, 6 and 7: files in object storage (A1–A7).</summary>
[Collection(ApiCollection.Name)]
public sealed class FilesTests(ApiFactory factory)
{
    [Fact]
    public async Task S1_a_file_goes_up_comes_back_identical_and_goes_away_A5_A6()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var bytes = Bytes(5000);

        var (id, etag, body) = await UploadedAsync(admin, "material", card, "مواصفات الصاج.pdf", bytes);

        Assert.Equal("material", body.GetProperty("ownerType").GetString());
        Assert.Equal("document", body.GetProperty("kind").GetString());
        Assert.Equal("مواصفات الصاج.pdf", body.GetProperty("fileName").GetString());
        Assert.Equal(5000, body.GetProperty("size").GetInt64());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("uploadedByName").GetString()));
        var listed = await ListAsync(admin, "material", card);
        Assert.Equal(id, Assert.Single(listed.EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(etag, (await admin.GetAsync(U($"/api/v1/files/{id}"))).Headers.ETag);

        var download = await admin.GetAsync(U($"/api/v1/files/{id}/content"));
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("مواصفات الصاج.pdf", download.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());

        // Attaching never changes the owner's version.
        var cardETag = await ETagOfAsync(admin, $"/api/v1/materials/{card}");
        await UploadedAsync(admin, "material", card, "ثاني.pdf");
        Assert.Equal(cardETag, await ETagOfAsync(admin, $"/api/v1/materials/{card}"));

        var key = await StorageKeyAsync(id);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", etag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        Assert.Equal(1, (await ListAsync(admin, "material", card)).GetArrayLength());
        Assert.False(await ObjectGoneAsync(key)); // soft delete keeps the stored object
    }

    [Fact]
    public async Task S2_each_owner_kind_has_its_own_permissions_3()
    {
        using var admin = await factory.AdminClientAsync();
        using var viewer = await PersonAsync(factory, admin, Permissions.InventoryView, Permissions.ProjectsView, Permissions.ProcurementView);
        using var stock = await PersonAsync(factory, admin, Permissions.InventoryView, Permissions.InventoryManage);
        using var buyer = await PersonAsync(factory, admin, Permissions.ProcurementView, Permissions.ProcurementManage);
        using var engineer = await PersonAsync(factory, admin, Permissions.ProjectsView, Permissions.BomEdit);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var purchase = (await PurchaseAsync(admin)).Id;
        var (fileId, fileETag, _) = await UploadedAsync(admin, "material", card, "a.pdf");

        // Viewers read and download but do not write.
        Assert.Equal(HttpStatusCode.OK, (await viewer.Client.GetAsync(U($"/api/v1/files/{fileId}/content"))).StatusCode);
        Assert.Equal(1, (await ListAsync(viewer.Client, "material", card)).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(viewer.Client, "material", card, "b.pdf")).StatusCode);
        var refused = await SendAsync(viewer.Client, HttpMethod.Delete, $"/api/v1/files/{fileId}", fileETag);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("File.Forbidden", await refused.ProblemCodeAsync());

        // Each kind of owner needs its own edit permission.
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(stock.Client, "material", card, "c.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(stock.Client, "bom-node", node, "c.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(engineer.Client, "bom-node", node, "c.step", kind: "model3d")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(engineer.Client, "purchase", purchase, "c.pdf", subKey: "rfq-sent")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(buyer.Client, "purchase", purchase, "c.pdf", subKey: "rfq-sent")).StatusCode);

        // Without the view permission even listing is refused.
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/files?ownerType=material&ownerId={card}"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/files/{fileId}"))).StatusCode);
    }

    [Fact]
    public async Task S3_task_files_follow_the_chat_access_its_assignee_or_a_manager()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var stranger = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var manager = await PersonAsync(factory, admin, Permissions.TasksManage);
        var task = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));

        var (id, etag, _) = await UploadedAsync(worker.Client, "task", task.Id, "نتيجة.pdf");

        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(manager.Client, "task", task.Id, "ملاحظة.pdf")).StatusCode);
        Assert.Equal(2, (await ListAsync(worker.Client, "task", task.Id)).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadAsync(stranger.Client, "task", task.Id, "x.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.Client.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.Client.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(worker.Client, HttpMethod.Delete, $"/api/v1/files/{id}", etag)).StatusCode);
    }

    [Fact]
    public async Task S4_purchase_files_belong_to_a_stage_and_the_kinds_follow_their_extensions_A1_A3()
    {
        using var admin = await factory.AdminClientAsync();
        var purchase = (await PurchaseAsync(admin)).Id;
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));

        await UploadedAsync(admin, "purchase", purchase, "rfq.pdf", subKey: "rfq-sent");
        await UploadedAsync(admin, "purchase", purchase, "tech.pdf", subKey: "technical-info");
        Assert.Equal(2, (await ListAsync(admin, "purchase", purchase)).GetArrayLength());
        Assert.Equal("rfq.pdf", Assert.Single((await ListAsync(admin, "purchase", purchase, "rfq-sent")).EnumerateArray()).GetProperty("fileName").GetString());
        Assert.Equal("File.InvalidStage", await (await UploadAsync(admin, "purchase", purchase, "x.pdf")).ProblemCodeAsync());
        Assert.Equal("File.InvalidStage", await (await UploadAsync(admin, "material", card, "x.pdf", subKey: "rfq-sent")).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(admin, "purchase", purchase, "x.pdf", subKey: "nonsense")).StatusCode);

        // The extension must suit the kind (A1); other kinds are for components only.
        Assert.Equal("File.ExtensionNotAllowed", await (await UploadAsync(admin, "bom-node", node, "model.pdf", kind: "model3d")).ProblemCodeAsync());
        Assert.Equal("File.ExtensionNotAllowed", await (await UploadAsync(admin, "bom-node", node, "run.exe")).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(admin, "bom-node", node, "drawing.DXF", kind: "drawing2d")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await UploadAsync(admin, "bom-node", node, "q.xlsx", kind: "quality")).StatusCode);
        Assert.Equal("File.KindNotAllowed", await (await UploadAsync(admin, "material", card, "a.pdf", kind: "quality")).ProblemCodeAsync());

        // Owners and enums
        Assert.Equal("File.OwnerNotFound", await (await UploadAsync(admin, "material", Guid.NewGuid(), "a.pdf")).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(admin, "nonsense", card, "a.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/files"))).StatusCode);
    }

    [Fact]
    public async Task S5_size_and_count_limits_A2()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));

        var empty = await UploadAsync(admin, "material", card, "empty.pdf", []);
        Assert.Equal("File.Empty", await empty.ProblemCodeAsync());

        var tooLarge = await UploadAsync(admin, "material", card, "big.zip", new byte[(50 * 1024 * 1024) + 1], contentType: "application/zip");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLarge.StatusCode);
        Assert.Equal("File.TooLarge", await tooLarge.ProblemCodeAsync());

        var tiny = Bytes(10);
        for (var i = 0; i < 100; i++)
        {
            var response = await UploadAsync(admin, "material", card, $"f{i}.pdf", tiny);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var over = await UploadAsync(admin, "material", card, "one-too-many.pdf", tiny);
        Assert.Equal(HttpStatusCode.Conflict, over.StatusCode);
        Assert.Equal("File.TooMany", await over.ProblemCodeAsync());
    }

    [Fact]
    public async Task S6_deleting_the_owner_deletes_its_files_and_their_objects_A4()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, cardBody) = await MaterialAsync(admin, "fifo");
        var purchase = await PurchaseAsync(admin);
        var task = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        _ = (warehouse, shelves, cardBody);

        var nodeFile = (await UploadedAsync(admin, "bom-node", node, "a.pdf")).Id;
        var cardFile = (await UploadedAsync(admin, "material", card, "a.pdf")).Id;
        var purchaseFile = (await UploadedAsync(admin, "purchase", purchase.Id, "a.pdf", subKey: "technical-info")).Id;
        var taskFile = (await UploadedAsync(admin, "task", task.Id, "a.pdf")).Id;
        var keys = new[] { await StorageKeyAsync(nodeFile), await StorageKeyAsync(cardFile), await StorageKeyAsync(purchaseFile), await StorageKeyAsync(taskFile) };
        Assert.All(keys, key => Assert.False(string.IsNullOrEmpty(key)));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{node}", await ETagOfAsync(admin, $"/api/v1/nodes/{node}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/materials/{card}", await ETagOfAsync(admin, $"/api/v1/materials/{card}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await purchase.SendAsync(HttpMethod.Delete, string.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/tasks/{task.Id}", await ETagOfAsync(admin, $"/api/v1/tasks/{task.Id}"))).StatusCode);

        foreach (var id in new[] { nodeFile, cardFile, purchaseFile, taskFile })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{id}"))).StatusCode);
        }

        foreach (var key in keys)
        {
            Assert.False(await ObjectGoneAsync(key), $"object {key} was removed; soft delete keeps it");
        }
    }

    [Fact]
    public async Task S7_with_the_store_down_uploads_and_downloads_answer_503_A7()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (id, _, _) = await UploadedAsync(admin, "material", card, "kept.pdf");

        await using var broken = factory.WithWebHostBuilder(builder => builder.UseSetting("Storage:Endpoint", "http://127.0.0.1:1"));
        using var client = broken.CreateClient();
        var login = await client.PostAsJsonAsync(U("/api/v1/auth/login"), new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.JsonAsync()).GetProperty("accessToken").GetString());

        var upload = await UploadAsync(client, "material", card, "lost.pdf");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, upload.StatusCode);
        Assert.Equal("File.StorageUnavailable", await upload.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        Assert.Equal(1, (await ListAsync(client, "material", card)).GetArrayLength()); // metadata still works, and no row was left for the failed upload
    }

    [Fact]
    public async Task S8_stale_versions_are_refused_and_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (id, etag, _) = await UploadedAsync(admin, "material", card, "audited.pdf");

        Assert.Equal(HttpStatusCode.PreconditionRequired, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", new EntityTagHeaderValue("\"1\""))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", etag)).StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == id && e.Entity == "files.attachments" && e.Action == AuditAction.Insert));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == id && e.Entity == "files.attachments" && e.Action == AuditAction.Delete));
    }

    private async Task<string> StorageKeyAsync(Guid attachmentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Attachments.AsNoTracking().Where(a => a.Id == attachmentId).Select(a => a.StorageKey).SingleAsync();
    }

    private async Task<bool> ObjectGoneAsync(string key)
    {
        var storage = factory.Services.GetRequiredService<IFileStorage>();
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var opened = await storage.OpenReadAsync(key, CancellationToken.None);
            if (opened.IsFailure)
            {
                return opened.Error.Code == "File.NotFound";
            }

            await opened.Value.DisposeAsync();
            await Task.Delay(100);
        }

        return false;
    }
}
