using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Files;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Files.FoldersApi;
using static Erp101.IntegrationTests.Files.PicturesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 18 §7 (folders part): the folder tree of a component and the files in it (D1 to D9).</summary>
[Collection(ApiCollection.Name)]
public sealed class FoldersTests(ApiFactory factory)
{
    private static readonly string[] ExpectedNames = ["آخر", "الرسومات", "داخلي"];

    private async Task<(HttpClient Admin, Guid Node)> NodeAsync()
    {
        var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        return (admin, node);
    }

    [Fact]
    public async Task A_folder_is_created_renamed_moved_and_deleted_with_etags_D1_D3_D4()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;

        var created = await CreateFolderAsync(admin, node, "  رسومات  ");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.JsonAsync();
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal("رسومات", body.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("parentId").ValueKind);
        Assert.Equal($"/api/v1/folders/{id}", created.Headers.Location?.OriginalString);
        Assert.NotNull(created.Headers.ETag);

        var (sub, _) = await FolderAsync(admin, node, "داخلي", id);
        var (other, otherETag) = await FolderAsync(admin, node, "آخر");

        // Rename: needs If-Match.
        Assert.Equal((HttpStatusCode)428, (await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{id}", null, new { name = "x" })).StatusCode);
        var renamed = await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{id}", created.Headers.ETag, new { name = "الرسومات" });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal("الرسومات", (await renamed.JsonAsync()).GetProperty("name").GetString());
        Assert.NotEqual(created.Headers.ETag, renamed.Headers.ETag);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{id}", created.Headers.ETag, new { name = "y" })).StatusCode);
        Assert.Equal("Folder.InvalidName", await (await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{id}", renamed.Headers.ETag, new { name = "a/b" })).ProblemCodeAsync());

        // Move "آخر" under the renamed folder, then back to the top level.
        var moved = await MoveFolderAsync(admin, other, otherETag, id);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(id, (await moved.JsonAsync()).GetProperty("parentId").GetGuid());
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await MoveFolderAsync(admin, other, otherETag, null)).StatusCode);
        var back = await MoveFolderAsync(admin, other, moved.Headers.ETag, null);
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await back.JsonAsync()).GetProperty("parentId").ValueKind);

        // List: by name, with the direct counts.
        var list = await FoldersAsync(admin, node);
        Assert.Equal(ExpectedNames, list.EnumerateArray().Select(f => f.GetProperty("name").GetString()!).Order(StringComparer.Ordinal));
        var top = list.EnumerateArray().Single(f => f.GetProperty("id").GetGuid() == id);
        Assert.Equal(1, top.GetProperty("folderCount").GetInt32());
        Assert.Equal(0, top.GetProperty("fileCount").GetInt32());

        // Delete needs the current ETag; it takes the sub-folders with it.
        Assert.Equal((HttpStatusCode)428, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{id}", created.Headers.ETag)).StatusCode);
        var current = (await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{id}", renamed.Headers.ETag, new { name = "الرسومات 2" })).Headers.ETag;
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{id}", current)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{sub}", current, new { name = "z" })).StatusCode); // the sub-folder went with it
        var left = await FoldersAsync(admin, node);
        Assert.Equal("آخر", Assert.Single(left.EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Names_are_unique_among_siblings_ignoring_case_depth_is_limited_D1()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;

        var (a, _) = await FolderAsync(admin, node, "Drawings");
        var taken = await CreateFolderAsync(admin, node, "drawings");
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal("Folder.NameTaken", await taken.ProblemCodeAsync());
        Assert.Equal("Folder.InvalidName", await (await CreateFolderAsync(admin, node, "   ")).ProblemCodeAsync());
        Assert.Equal("Folder.InvalidName", await (await CreateFolderAsync(admin, node, new string('x', 121))).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateFolderAsync(admin, node, "x", ownerType: "nonsense")).StatusCode);
        Assert.Equal("Folder.OwnerNotSupported", await (await CreateFolderAsync(admin, node, "x", ownerType: "material")).ProblemCodeAsync());
        Assert.Equal("Folder.NotFound", await (await CreateFolderAsync(admin, node, "x", Guid.NewGuid())).ProblemCodeAsync());

        // The same name under another parent is fine; renaming into a taken name is refused.
        var (b, bETag) = await FolderAsync(admin, node, "Other");
        var child = await CreateFolderAsync(admin, node, "drawings", b);
        Assert.Equal(HttpStatusCode.Created, child.StatusCode);
        var childId = (await child.JsonAsync()).GetProperty("id").GetGuid();
        var clash = await SendAsync(admin, HttpMethod.Patch, $"/api/v1/folders/{b}", bETag, new { name = "DRAWINGS" });
        Assert.Equal("Folder.NameTaken", await clash.ProblemCodeAsync());
        Assert.Equal("Folder.NameTaken", await (await MoveFolderAsync(admin, childId, child.Headers.ETag, null)).ProblemCodeAsync()); // would meet "Drawings" at the top level

        // Ten levels are allowed, the eleventh is not.
        Guid? parent = null;
        for (var i = 1; i <= FolderRules.MaxDepth; i++)
        {
            parent = (await FolderAsync(admin, node, $"level {i}", parent)).Id;
        }

        var tooDeep = await CreateFolderAsync(admin, node, "level 11", parent);
        Assert.Equal(HttpStatusCode.BadRequest, tooDeep.StatusCode);
        Assert.Equal("Folder.TooDeep", await tooDeep.ProblemCodeAsync());
    }

    [Fact]
    public async Task A_folder_never_moves_into_itself_or_a_sub_folder_nor_into_another_component_D3()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (otherNode, _, _) = await AddAsync(admin, root);

        var (a, aETag) = await FolderAsync(admin, node, "A");
        var (b, _) = await FolderAsync(admin, node, "B", a);
        var (c, _) = await FolderAsync(admin, node, "C", b);
        var (foreign, _) = await FolderAsync(admin, otherNode, "foreign");

        var intoSelf = await MoveFolderAsync(admin, a, aETag, a);
        Assert.Equal(HttpStatusCode.Conflict, intoSelf.StatusCode);
        Assert.Equal("Folder.Cycle", await intoSelf.ProblemCodeAsync());
        Assert.Equal("Folder.Cycle", await (await MoveFolderAsync(admin, a, aETag, c)).ProblemCodeAsync());

        var wrong = await MoveFolderAsync(admin, a, aETag, foreign);
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal("Folder.WrongOwner", await wrong.ProblemCodeAsync());
        Assert.Equal("Folder.WrongOwner", await (await CreateFolderAsync(admin, node, "x", foreign)).ProblemCodeAsync());
        Assert.Equal("Folder.NotFound", await (await MoveFolderAsync(admin, a, aETag, Guid.NewGuid())).ProblemCodeAsync());

        // A file moves only inside its component too.
        var (file, fileETag, _) = await UploadedAsync(admin, "bom-node", node, "a.pdf");
        var fileWrong = await MoveFileAsync(admin, file, fileETag, foreign);
        Assert.Equal("Folder.WrongOwner", await fileWrong.ProblemCodeAsync());
    }

    private static async Task<JsonElement> SummaryAsync(HttpClient client, params Guid[] ids)
    {
        var response = await client.GetAsync(U($"/api/v1/folders/summary?ownerIds={string.Join(',', ids)}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    private static (int Folders, int Files)? Counts(JsonElement summary, Guid id)
    {
        foreach (var item in summary.EnumerateArray())
        {
            if (item.GetProperty("ownerId").GetGuid() == id)
            {
                return (item.GetProperty("folderCount").GetInt32(), item.GetProperty("fileCount").GetInt32());
            }
        }

        return null;
    }

    [Fact]
    public async Task The_summary_counts_top_level_folders_and_files_per_component_not_pictures_or_deleted_D10()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (other, _, _) = await AddAsync(admin, root);

        var (outer, _) = await FolderAsync(admin, node, "Outer");
        await FolderAsync(admin, node, "Inner", outer); // not top level
        var (gone, goneETag) = await FolderAsync(admin, node, "Gone");
        await UploadToFolderAsync(admin, node, "in-folder.pdf", outer); // not top level
        await UploadedAsync(admin, "bom-node", node, "top1.pdf");
        var (deleted, deletedETag, _) = await UploadedAsync(admin, "bom-node", node, "top2.pdf");
        await UploadedAsync(admin, "bom-node", node, "top3.zip");
        Assert.Equal(HttpStatusCode.OK, (await PutImageAsync(admin, node, (await admin.GetAsync(U($"/api/v1/nodes/{node}"))).Headers.ETag)).StatusCode);

        var before = await SummaryAsync(admin, node, other);
        Assert.Equal((2, 3), Counts(before, node));
        Assert.Equal((0, 0), Counts(before, other));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{gone}", goneETag)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{deleted}", deletedETag)).StatusCode);
        Assert.Equal((1, 2), Counts(await SummaryAsync(admin, node), node));
    }

    [Fact]
    public async Task The_summary_leaves_out_unknown_ids_refuses_more_than_200_and_needs_view_D8_D10()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        await FolderAsync(admin, node, "A");

        var ghost = Guid.NewGuid();
        var seen = await SummaryAsync(viewer.Client, node, ghost);
        Assert.Equal(1, seen.GetArrayLength());
        Assert.Equal((1, 0), Counts(seen, node));

        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/folders/summary?ownerIds={node}"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/folders/summary"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/folders/summary?ownerIds=not-an-id"))).StatusCode);
        var max = string.Join(',', Enumerable.Range(0, 200).Select(_ => Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/folders/summary?ownerIds={max}"))).StatusCode);
        var tooMany = await admin.GetAsync(U($"/api/v1/folders/summary?ownerIds={max},{Guid.NewGuid()}"));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal("Folder.SummaryTooMany", await tooMany.ProblemCodeAsync());
    }

    [Fact]
    public async Task Only_whoever_may_edit_the_component_changes_folders_the_viewer_reads_D8()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        using var engineer = await PersonAsync(factory, admin, Permissions.ProjectsView, Permissions.BomEdit);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        var (id, etag) = await FolderAsync(admin, node, "A");
        var (file, fileETag, _) = await UploadedAsync(admin, "bom-node", node, "a.pdf");

        Assert.Equal(1, (await FoldersAsync(viewer.Client, node)).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await CreateFolderAsync(viewer.Client, node, "B")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(viewer.Client, HttpMethod.Patch, $"/api/v1/folders/{id}", etag, new { name = "C" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await MoveFolderAsync(viewer.Client, id, etag, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(viewer.Client, HttpMethod.Delete, $"/api/v1/folders/{id}", etag)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await MoveFileAsync(viewer.Client, file, fileETag, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await UploadToFolderAsync(viewer.Client, node, "b.pdf", id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/folders?ownerType=bom-node&ownerId={node}"))).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await CreateFolderAsync(engineer.Client, node, "B")).StatusCode);
    }

    [Fact]
    public async Task Files_go_into_folders_list_by_folder_and_move_D2_D5()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        var (folder, _) = await FolderAsync(admin, node, "Drawings");

        // The kind is left out: it follows the extension (D5). A DWG waits for its preview (V1).
        var inFolder = await UploadToFolderAsync(admin, node, "plan.dwg", folder);
        Assert.Equal(HttpStatusCode.Created, inFolder.StatusCode);
        var plan = await inFolder.JsonAsync();
        Assert.Equal("drawing2d", plan.GetProperty("kind").GetString());
        Assert.Equal(folder, plan.GetProperty("folderId").GetGuid());
        Assert.Equal("pending", plan.GetProperty("previewStatus").GetString());
        var model = await (await UploadToFolderAsync(admin, node, "part.STEP", folder)).JsonAsync();
        Assert.Equal("model3d", model.GetProperty("kind").GetString());
        Assert.Equal("none", model.GetProperty("previewStatus").GetString());
        var top = await (await UploadToFolderAsync(admin, node, "sheet.zip", null)).JsonAsync();
        Assert.Equal("document", top.GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, top.GetProperty("folderId").ValueKind);

        var refused = await UploadToFolderAsync(admin, node, "run.exe", folder);
        Assert.Equal("File.ExtensionNotAllowed", await refused.ProblemCodeAsync());
        Assert.Contains("dwg", await refused.Content.ReadAsStringAsync());
        Assert.Equal("Folder.NotFound", await (await UploadToFolderAsync(admin, node, "a.pdf", Guid.NewGuid())).ProblemCodeAsync());

        // List: one folder at a time, or everything with all=true.
        Assert.Equal(2, (await FilesInAsync(admin, node, folder)).GetArrayLength());
        Assert.Equal("sheet.zip", Assert.Single((await FilesInAsync(admin, node)).EnumerateArray()).GetProperty("fileName").GetString());
        Assert.Equal(3, (await FilesInAsync(admin, node, all: true)).GetArrayLength());
        var counted = (await FoldersAsync(admin, node)).EnumerateArray().Single();
        Assert.Equal(2, counted.GetProperty("fileCount").GetInt32());

        // Move a file: to the top level and back, needs If-Match, and the file keeps its bytes.
        var id = model.GetProperty("id").GetGuid();
        var etag = (await admin.GetAsync(U($"/api/v1/files/{id}"))).Headers.ETag;
        Assert.Equal((HttpStatusCode)428, (await MoveFileAsync(admin, id, null, null)).StatusCode);
        var moved = await MoveFileAsync(admin, id, etag, null);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await moved.JsonAsync()).GetProperty("folderId").ValueKind);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await MoveFileAsync(admin, id, etag, folder)).StatusCode);
        Assert.Equal(2, (await FilesInAsync(admin, node)).GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        var again = await MoveFileAsync(admin, id, moved.Headers.ETag, folder);
        Assert.Equal(folder, (await again.JsonAsync()).GetProperty("folderId").GetGuid());
    }

    [Fact]
    public async Task A_folder_holds_at_most_100_files_and_the_top_level_counts_on_its_own_D2()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        var (full, _) = await FolderAsync(admin, node, "Full");
        var (empty, _) = await FolderAsync(admin, node, "Empty");

        for (var i = 0; i < AttachmentRules.MaxPerFolder; i++)
        {
            var response = await UploadToFolderAsync(admin, node, $"f{i}.pdf", full);
            Assert.True(response.StatusCode == HttpStatusCode.Created, $"file {i} → {(int)response.StatusCode}");
        }

        var over = await UploadToFolderAsync(admin, node, "over.pdf", full);
        Assert.Equal(HttpStatusCode.Conflict, over.StatusCode);
        Assert.Equal("File.TooMany", await over.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Created, (await UploadToFolderAsync(admin, node, "other.pdf", empty)).StatusCode); // another folder has room
        Assert.Equal(HttpStatusCode.Created, (await UploadToFolderAsync(admin, node, "top.pdf", null)).StatusCode); // so does the top level

        // A move into the full folder is refused too.
        var (file, fileETag, _) = await UploadedAsync(admin, "bom-node", node, "more.pdf");
        Assert.Equal("File.TooMany", await (await MoveFileAsync(admin, file, fileETag, full)).ProblemCodeAsync());
    }

    [Fact]
    public async Task Deleting_a_folder_removes_its_sub_folders_files_and_objects_D4()
    {
        var (admin, node) = await NodeAsync();
        using var owner = admin;
        var (outer, outerETag) = await FolderAsync(admin, node, "Outer");
        var (inner, _) = await FolderAsync(admin, node, "Inner", outer);
        var (keep, _) = await FolderAsync(admin, node, "Keep");
        var a = (await (await UploadToFolderAsync(admin, node, "a.pdf", outer)).JsonAsync()).GetProperty("id").GetGuid();
        var b = (await (await UploadToFolderAsync(admin, node, "b.pdf", inner)).JsonAsync()).GetProperty("id").GetGuid();
        var kept = (await (await UploadToFolderAsync(admin, node, "k.pdf", keep)).JsonAsync()).GetProperty("id").GetGuid();
        var keys = new[] { await StorageKeyAsync(a), await StorageKeyAsync(b) };

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/folders/{outer}", outerETag)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{a}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{b}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/files/{kept}"))).StatusCode);
        Assert.Equal("Keep", Assert.Single((await FoldersAsync(admin, node)).EnumerateArray()).GetProperty("name").GetString());
        foreach (var key in keys)
        {
            Assert.True(await ObjectGoneAsync(key));
        }

        // Every change is audited (D9).
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == outer && e.Entity == "files.folders" && e.Action == AuditAction.Insert));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == outer && e.Entity == "files.folders" && e.Action == AuditAction.Delete));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == inner && e.Entity == "files.folders" && e.Action == AuditAction.Delete));
    }

    [Fact]
    public async Task Deleting_the_component_deletes_its_folders_and_files_D7()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var nodeETag = await ETagOfAsync(admin, $"/api/v1/nodes/{node}");
        var (folder, _) = await FolderAsync(admin, node, "Docs");
        var (sub, _) = await FolderAsync(admin, node, "Sub", folder);
        var file = (await (await UploadToFolderAsync(admin, node, "a.pdf", sub)).JsonAsync()).GetProperty("id").GetGuid();
        var key = await StorageKeyAsync(file);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{node}", nodeETag)).StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.Folders.IgnoreQueryFilters().CountAsync(f => f.OwnerId == node && f.IsDeleted));
        Assert.False(await db.Folders.AnyAsync(f => f.OwnerId == node));
        Assert.True(await ObjectGoneAsync(key));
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
