using System.Net;
using System.Net.Http.Headers;
using Erp101.Application.Abstractions.Storage;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Files.PicturesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Security: a deleted file frees its storage, the file cap cannot be raced, and served types are never the client's.</summary>
[Collection(ApiCollection.Name)]
public sealed class AttachmentLifecycleTests(ApiFactory factory)
{
    [Fact]
    public async Task Deleting_a_file_removes_the_object_and_keeps_the_row()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (id, etag, _) = await UploadedAsync(admin, "bom-node", root, "plan.pdf");
        var key = await KeyOfAsync(id);

        var delete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", etag);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.False(await ObjectExistsAsync(key));
        Assert.True(await RowIsSoftDeletedAsync(id));
    }

    [Fact]
    public async Task Replacing_a_picture_removes_the_previous_object()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        var first = await PutImageAsync(admin, node, etag);
        var firstId = (await first.JsonAsync()).GetProperty("imageId").GetGuid();
        var key = await KeyOfAsync(firstId);

        var second = await PutImageAsync(admin, node, first.Headers.ETag, bytes: Png(900, 5));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.False(await ObjectExistsAsync(key));
    }

    [Fact]
    public async Task A_picture_whose_bytes_are_not_a_picture_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);

        var put = await PutImageAsync(admin, node, etag, bytes: "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray());

        Assert.Equal("File.ContentMismatch", await put.ProblemCodeAsync());
    }

    [Fact]
    public async Task The_picture_is_served_sandboxed()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root);
        await PutImageAsync(admin, node, etag);

        var served = await GetImageAsync(admin, node);

        Assert.Equal("default-src 'none'; sandbox", served.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task A_download_never_repeats_the_uploaders_content_type()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var upload = await UploadAsync(admin, "bom-node", root, "archive.zip", contentType: "text/html");
        var id = (await upload.JsonAsync()).GetProperty("id").GetGuid();

        var download = await admin.GetAsync(U($"/api/v1/files/{id}/content"));

        Assert.Equal("application/octet-stream", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("default-src 'none'; sandbox", download.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task The_file_cap_holds_when_another_upload_lands_first()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        await UploadedAsync(admin, "bom-node", root, "seed.pdf");
        await FillAsync(root, 98); // 99 live files
        await using var holder = await HeldLock.AdvisoryAsync(factory, "files:owner", root);

        var upload = UploadAsync(admin, "bom-node", root, "late.pdf");
        await HeldLock.AssertBlocksAsync(upload);
        await holder.ExecuteAsync(CopyOneRow, root, 1);
        await holder.CommitAsync();

        Assert.Equal("File.TooMany", await (await upload).ProblemCodeAsync());
    }

    private const string CopyOneRow = """
        INSERT INTO files.attachments (id, owner_type, owner_id, sub_key, kind, file_name, content_type, size, storage_key, uploaded_by, created_at, created_by, is_deleted)
        SELECT gen_random_uuid(), owner_type, owner_id, sub_key, kind, file_name, content_type, size, 'filler/' || gen_random_uuid(), uploaded_by, created_at, created_by, false
        FROM files.attachments, generate_series(1, @p1) WHERE owner_id = @p0 AND file_name = 'seed.pdf' AND is_deleted = false LIMIT @p1
        """;

    private async Task FillAsync(Guid ownerId, int count)
    {
        await using var connection = new Npgsql.NpgsqlConnection(factory.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(CopyOneRow, connection);
        command.Parameters.AddWithValue("p0", ownerId);
        command.Parameters.AddWithValue("p1", count);
        Assert.Equal(count, await command.ExecuteNonQueryAsync());
    }

    private async Task<string> KeyOfAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Attachments.IgnoreQueryFilters().Where(a => a.Id == id).Select(a => a.StorageKey).SingleAsync();
    }

    private async Task<bool> RowIsSoftDeletedAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Attachments.IgnoreQueryFilters().AnyAsync(a => a.Id == id && a.IsDeleted);
    }

    private async Task<bool> ObjectExistsAsync(string key)
    {
        var storage = factory.Services.GetRequiredService<IFileStorage>();
        var opened = await storage.OpenReadAsync(key, CancellationToken.None);
        if (opened.IsSuccess)
        {
            await opened.Value.DisposeAsync();
        }

        return opened.IsSuccess;
    }
}
