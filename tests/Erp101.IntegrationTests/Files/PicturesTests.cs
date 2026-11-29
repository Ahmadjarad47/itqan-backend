using System.Net;
using System.Net.Http.Headers;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Files;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Files.PicturesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 10 §7: a component's picture (I1–I10).</summary>
[Collection(ApiCollection.Name)]
public sealed class PicturesTests(ApiFactory factory)
{
    private const int TwoMegabytes = 2 * 1024 * 1024;

    [Fact]
    public async Task S1_a_picture_is_stored_pointed_to_by_the_node_and_served_back_I8()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, root, _, _) = await CreateProjectAsync(admin);
        var (node, code, etag) = await AddAsync(admin, root);
        var bytes = Png(3000);

        var put = await PutImageAsync(admin, node, etag, bytes: bytes);

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var body = await put.JsonAsync();
        var imageId = body.GetProperty("imageId").GetGuid();
        Assert.NotEqual(etag, put.Headers.ETag);
        Assert.Equal(put.Headers.ETag, await ETagOfAsync(admin, $"/api/v1/nodes/{node}")); // the answer carries the node's new version
        Assert.Equal(imageId, (await (await admin.GetAsync(U($"/api/v1/nodes/{node}"))).JsonAsync()).GetProperty("imageId").GetGuid());

        // Tree item and the parent's children list carry it too.
        Assert.Equal(imageId, NodeByCode(await TreeAsync(admin, projectId), code).GetProperty("imageId").GetGuid());
        var rootBody = await (await admin.GetAsync(U($"/api/v1/nodes/{root}"))).JsonAsync();
        Assert.Equal(imageId, rootBody.GetProperty("children").EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == node).GetProperty("imageId").GetGuid());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, rootBody.GetProperty("imageId").ValueKind);

        var download = await GetImageAsync(admin, node);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal("image/png", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"\"{imageId}\"", download.Headers.ETag?.Tag);
        Assert.True(download.Headers.CacheControl is { Private: true, MaxAge: { } age } && age == TimeSpan.FromDays(1));
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Null(download.Content.Headers.ContentDisposition?.DispositionType); // shown inline, it is an <img> source

        // The picture is a normal row of kind image, kept as kebab-case text, owned by the node.
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var row = await db.Attachments.AsNoTracking().SingleAsync(a => a.Id == imageId);
        Assert.Equal((AttachmentOwnerType.BomNode, node, AttachmentKind.Image, "part.png"), (row.OwnerType, row.OwnerId, row.Kind, row.FileName));
        var stored = await db.Database.SqlQuery<string>($"select kind as \"Value\" from files.attachments where id = {imageId}").SingleAsync();
        Assert.Equal("image", stored);
    }

    [Fact]
    public async Task S2_replacing_removes_the_old_row_and_object_I4()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        var first = await PutImageAsync(admin, node, etag, "one.png", Png(1200, 1));
        var firstId = (await first.JsonAsync()).GetProperty("imageId").GetGuid();
        var firstKey = await StorageKeyAsync(firstId);
        var secondBytes = Png(1800, 9);

        var second = await PutImageAsync(admin, node, first.Headers.ETag, "two.webp", secondBytes, "image/webp");

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var secondId = (await second.JsonAsync()).GetProperty("imageId").GetGuid();
        Assert.NotEqual(firstId, secondId);
        Assert.False(await ObjectGoneAsync(firstKey)); // soft delete keeps the stored object
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{firstId}"))).StatusCode);
        Assert.Equal(1, await ImageRowsAsync(node));
        var served = await GetImageAsync(admin, node, $"\"{firstId}\""); // the old validator no longer matches
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal(secondBytes, await served.Content.ReadAsByteArrayAsync());
        Assert.Equal("image/webp", served.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task S3_deleting_clears_the_pointer_the_row_and_the_object_I5()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, root, _, _) = await CreateProjectAsync(admin);
        var (node, code, etag) = await AddAsync(admin, root);
        var put = await PutImageAsync(admin, node, etag);
        var imageId = (await put.JsonAsync()).GetProperty("imageId").GetGuid();
        var key = await StorageKeyAsync(imageId);

        var delete = await DeleteImageAsync(admin, node, put.Headers.ETag);

        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, (await delete.JsonAsync()).GetProperty("imageId").ValueKind);
        Assert.NotEqual(put.Headers.ETag, delete.Headers.ETag);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, NodeByCode(await TreeAsync(admin, projectId), code).GetProperty("imageId").ValueKind);
        Assert.False(await ObjectGoneAsync(key)); // soft delete keeps the stored object
        Assert.Equal(0, await ImageRowsAsync(node));
        var gone = await GetImageAsync(admin, node);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Equal("BomNode.ImageNotFound", await gone.ProblemCodeAsync());
        var again = await DeleteImageAsync(admin, node, delete.Headers.ETag);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal("BomNode.ImageNotFound", await again.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await GetImageAsync(admin, Guid.NewGuid())).StatusCode);
    }

    [Fact]
    public async Task S4_size_extension_and_content_type_are_checked_I1_I2()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);

        var tooLarge = await PutImageAsync(admin, node, etag, bytes: Png(TwoMegabytes + 1));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLarge.StatusCode);
        Assert.Equal("File.TooLarge", await tooLarge.ProblemCodeAsync());

        var gif = await PutImageAsync(admin, node, etag, "anim.gif", contentType: "image/gif");
        Assert.Equal(HttpStatusCode.BadRequest, gif.StatusCode);
        Assert.Equal("File.ExtensionNotAllowed", await gif.ProblemCodeAsync());
        Assert.Equal("File.ExtensionNotAllowed", await (await PutImageAsync(admin, node, etag, "plan.pdf", contentType: "application/pdf")).ProblemCodeAsync());

        var html = await PutImageAsync(admin, node, etag, "trick.png", contentType: "text/html");
        Assert.Equal(HttpStatusCode.BadRequest, html.StatusCode);
        Assert.Equal("File.ContentTypeNotAllowed", await html.ProblemCodeAsync());
        Assert.Equal("File.ContentTypeNotAllowed", await (await PutImageAsync(admin, node, etag, "x.png", contentType: "image/svg+xml")).ProblemCodeAsync());

        var empty = await PutImageAsync(admin, node, etag, bytes: []);
        Assert.Equal("File.Empty", await empty.ProblemCodeAsync());

        using var noFile = new MultipartFormDataContent { { new StringContent("x"), "other" } };
        using var request = new HttpRequestMessage(HttpMethod.Put, U($"/api/v1/nodes/{node}/image")) { Content = noFile };
        request.Headers.IfMatch.Add(etag);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.SendAsync(request)).StatusCode);

        // Refusals changed nothing: no row, same version. Exactly 2 MB, jpeg and uppercase names pass.
        Assert.Equal(0, await ImageRowsAsync(node));
        Assert.Equal(etag, await ETagOfAsync(admin, $"/api/v1/nodes/{node}"));
        Assert.Equal(HttpStatusCode.OK, (await PutImageAsync(admin, node, etag, "BIG.JPG", Png(TwoMegabytes), "image/jpeg")).StatusCode);
    }

    [Fact]
    public async Task S5_changing_needs_bom_edit_and_reading_needs_projects_view()
    {
        using var admin = await factory.AdminClientAsync();
        using var engineer = await PersonAsync(factory, admin, Permissions.ProjectsView, Permissions.BomEdit);
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);

        Assert.Equal(HttpStatusCode.Forbidden, (await PutImageAsync(viewer.Client, node, etag)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutImageAsync(nobody.Client, node, etag)).StatusCode);
        var put = await PutImageAsync(engineer.Client, node, etag);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await GetImageAsync(viewer.Client, node)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetImageAsync(nobody.Client, node)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteImageAsync(viewer.Client, node, put.Headers.ETag)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await DeleteImageAsync(nobody.Client, node, put.Headers.ETag)).StatusCode);
        Assert.Equal(1, await ImageRowsAsync(node));
        Assert.Equal(HttpStatusCode.OK, (await DeleteImageAsync(engineer.Client, node, put.Headers.ETag)).StatusCode);

        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetImageAsync(anonymous, node)).StatusCode);
    }

    [Fact]
    public async Task S6_a_matching_if_none_match_answers_304_without_the_bytes_I8()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        var imageId = (await (await PutImageAsync(admin, node, etag)).JsonAsync()).GetProperty("imageId").GetGuid();

        var notModified = await GetImageAsync(admin, node, $"\"{imageId}\"");
        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
        Assert.Empty(await notModified.Content.ReadAsByteArrayAsync());
        Assert.Equal($"\"{imageId}\"", notModified.Headers.ETag?.Tag);
        Assert.True(notModified.Headers.CacheControl is { Private: true, MaxAge: { } age } && age == TimeSpan.FromDays(1));

        Assert.Equal(HttpStatusCode.NotModified, (await GetImageAsync(admin, node, $"W/\"{imageId}\"")).StatusCode);
        Assert.Equal(HttpStatusCode.NotModified, (await GetImageAsync(admin, node, $"\"{Guid.NewGuid()}\", \"{imageId}\"")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetImageAsync(admin, node, $"\"{Guid.NewGuid()}\"")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetImageAsync(admin, node, "\"not-an-id\"")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetImageAsync(admin, node)).StatusCode);

        // The 304 still needs the permission.
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetImageAsync(nobody.Client, node, $"\"{imageId}\"")).StatusCode);
    }

    [Fact]
    public async Task S7_pictures_stay_out_of_the_file_lists_and_the_file_endpoints_refuse_them_I3_I7()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        var doc = (await UploadedAsync(admin, "bom-node", node, "spec.pdf")).Id;
        var put = await PutImageAsync(admin, node, etag);
        var imageId = (await put.JsonAsync()).GetProperty("imageId").GetGuid();

        var normal = await ListAsync(admin, "bom-node", node);
        Assert.Equal(doc, Assert.Single(normal.EnumerateArray()).GetProperty("id").GetGuid());
        var asked = await (await admin.GetAsync(U($"/api/v1/files?ownerType=bom-node&ownerId={node}&kind=image"))).JsonAsync();
        var picture = Assert.Single(asked.EnumerateArray());
        Assert.Equal(imageId, picture.GetProperty("id").GetGuid());
        Assert.Equal("image", picture.GetProperty("kind").GetString());
        var documents = await (await admin.GetAsync(U($"/api/v1/files?ownerType=bom-node&ownerId={node}&kind=document"))).JsonAsync();
        Assert.Equal(doc, Assert.Single(documents.EnumerateArray()).GetProperty("id").GetGuid());

        // Pictures are not uploaded or deleted as plain files.
        var viaFiles = await UploadAsync(admin, "bom-node", node, "x.png", kind: "image", contentType: "image/png");
        Assert.Equal(HttpStatusCode.BadRequest, viaFiles.StatusCode);
        Assert.Equal("File.UseImageEndpoint", await viaFiles.ProblemCodeAsync());
        var wrongOwner = await UploadAsync(admin, "task", Guid.NewGuid(), "x.png", kind: "image", contentType: "image/png");
        Assert.Equal(HttpStatusCode.BadRequest, wrongOwner.StatusCode);
        var fileETag = await ETagOfAsync(admin, $"/api/v1/files/{imageId}");
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{imageId}", fileETag);
        Assert.Equal(HttpStatusCode.BadRequest, deleted.StatusCode);
        Assert.Equal("File.UseImageEndpoint", await deleted.ProblemCodeAsync());
        Assert.Equal(1, await ImageRowsAsync(node));

        // A viewer of the component may still list its files, without the picture.
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        Assert.Equal(1, (await ListAsync(viewer.Client, "bom-node", node)).GetArrayLength());
    }

    [Fact]
    public async Task S8_deleting_the_component_or_its_project_removes_the_picture_I6()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, nodeETag) = await AddAsync(admin, root);
        var (otherProject, otherRoot, _, _) = await CreateProjectAsync(admin);
        var (otherNode, _, otherNodeETag) = await AddAsync(admin, otherRoot);

        var nodePicture = (await (await PutImageAsync(admin, node, nodeETag)).JsonAsync()).GetProperty("imageId").GetGuid();
        var otherPicture = (await (await PutImageAsync(admin, otherNode, otherNodeETag)).JsonAsync()).GetProperty("imageId").GetGuid();
        var keys = new[] { await StorageKeyAsync(nodePicture), await StorageKeyAsync(otherPicture) };

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{node}", await ETagOfAsync(admin, $"/api/v1/nodes/{node}"))).StatusCode);
        var project = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{otherProject}", await ETagOfAsync(admin, $"/api/v1/projects/{otherProject}"));
        Assert.Equal(HttpStatusCode.NoContent, project.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{nodePicture}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{otherPicture}"))).StatusCode);
        foreach (var key in keys)
        {
            Assert.False(await ObjectGoneAsync(key), $"object {key} was removed; soft delete keeps it");
        }
    }

    [Fact]
    public async Task S9_both_writes_need_the_current_version_I9()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, code, etag) = await AddAsync(admin, root);

        Assert.Equal(HttpStatusCode.PreconditionRequired, (await PutImageAsync(admin, node, null)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await DeleteImageAsync(admin, node, null)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await PutImageAsync(admin, node, new EntityTagHeaderValue("\"1\""))).StatusCode);
        Assert.Equal(0, await ImageRowsAsync(node)); // a refused upload leaves no row (and stored nothing)

        var put = await PutImageAsync(admin, node, etag);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await PutImageAsync(admin, node, etag)).StatusCode); // the old version after a change
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await DeleteImageAsync(admin, node, etag)).StatusCode);

        // Editing the data with the picture's version works, and the picture survives it.
        var update = await UpdateAsync(admin, node, put.Headers.ETag!, code);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.NotEqual(Guid.Empty, (await update.JsonAsync()).GetProperty("imageId").GetGuid());
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await DeleteImageAsync(admin, node, put.Headers.ETag)).StatusCode); // the data edit moved the version on
        Assert.Equal(HttpStatusCode.NotFound, (await PutImageAsync(admin, Guid.NewGuid(), etag)).StatusCode);
    }

    private async Task<int> ImageRowsAsync(Guid nodeId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Attachments.AsNoTracking().CountAsync(a => a.OwnerId == nodeId && a.Kind == AttachmentKind.Image);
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
