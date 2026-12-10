using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 17 §6: the allowed extensions of each kind are stored and editable (F1 to F3).</summary>
[Collection(ApiCollection.Name)]
public sealed class FileTypesTests(ApiFactory factory)
{
    private static async Task<(JsonElement Row, EntityTagHeaderValue ETag)> RowAsync(HttpClient client, string kind)
    {
        var response = await client.GetAsync(U("/api/v1/files/types"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var row = (await response.JsonAsync()).EnumerateArray().Single(r => r.GetProperty("kind").GetString() == kind);
        return (row, new EntityTagHeaderValue($"\"{row.GetProperty("version").GetUInt32()}\""));
    }

    private static object Body(IEnumerable<string> extensions) => new { extensions };

    private static object Body(params string[] extensions) => new { extensions };

    private static string[] Extensions(JsonElement row) => [.. row.GetProperty("extensions").EnumerateArray().Select(e => e.GetString()!)];

    [Fact]
    public async Task Types_are_listed_for_any_signed_in_user_and_edited_with_admin_fields()
    {
        using var admin = await factory.AdminClientAsync();
        using var reader = await PersonAsync(factory, admin, Permissions.ProcurementView);

        var response = await reader.Client.GetAsync(U("/api/v1/files/types"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = (await response.JsonAsync()).EnumerateArray().ToList();
        Assert.Equal(["drawing2d", "model3d", "quality", "document"], list.Select(r => r.GetProperty("kind").GetString()));
        Assert.Equal(["pdf", "dxf", "dwg"], Extensions(list[0]));
        Assert.Equal("نموذج ثلاثي الأبعاد", list[1].GetProperty("label").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(U("/api/v1/files/types"))).StatusCode);

        var (row, etag) = await RowAsync(admin, "quality");
        var refused = await SendAsync(reader.Client, HttpMethod.Put, "/api/v1/files/types/quality", etag, Body("pdf"));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(Extensions(row), Extensions((await RowAsync(admin, "quality")).Row));
    }

    [Fact]
    public async Task An_edit_returns_the_row_and_a_new_etag_and_the_checks_answer_their_codes()
    {
        using var admin = await factory.AdminClientAsync();
        var (row, etag) = await RowAsync(admin, "quality");
        var original = Extensions(row);

        var saved = await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", etag, Body(" .PDF", "docx", "xlsx", "PDF", "dwg"));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var body = await saved.JsonAsync();
        Assert.Equal("quality", body.GetProperty("kind").GetString());
        Assert.Equal(["pdf", "docx", "xlsx", "dwg"], Extensions(body));
        Assert.NotEqual(etag, saved.Headers.ETag);
        Assert.Equal(saved.Headers.ETag, (await RowAsync(admin, "quality")).ETag);

        // The old ETag is stale now; no If-Match at all is 428.
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", etag, Body("pdf"))).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", null, Body("pdf"))).StatusCode);

        var current = saved.Headers.ETag;
        var bad = await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", current, Body("pdf", "a.b"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("FileType.InvalidExtension", await bad.ProblemCodeAsync());
        Assert.Equal("FileType.Empty", await (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", current, Body(Array.Empty<string>()))).ProblemCodeAsync());
        Assert.Equal("FileType.TooMany", await (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", current, new { extensions = Enumerable.Range(0, 51).Select(i => $"e{i}") })).ProblemCodeAsync());

        // The picture has no editable list; an unknown kind is a bad request.
        var image = await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/image", current, Body("png"));
        Assert.Equal(HttpStatusCode.NotFound, image.StatusCode);
        Assert.Equal("FileType.NotFound", await image.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/nonsense", current, Body("png"))).StatusCode);

        // Back to what it was, so other tests see the built-in list.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/quality", current, Body(original))).StatusCode);
    }

    [Fact]
    public async Task An_upload_follows_the_stored_list_F3_F4()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (row, etag) = await RowAsync(admin, "model3d");
        var original = Extensions(row);

        var before = await UploadAsync(admin, "bom-node", node, "asm.sldasm", kind: "model3d");
        Assert.Equal(HttpStatusCode.BadRequest, before.StatusCode);
        Assert.Equal("File.ExtensionNotAllowed", await before.ProblemCodeAsync());

        var saved = await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/model3d", etag, Body(original.Append("sldasm")));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var (fileId, fileETag, body) = await UploadedAsync(admin, "bom-node", node, "a.sldasm", kind: "model3d");
        Assert.Equal("application/octet-stream", body.GetProperty("contentType").GetString());

        // Removing an extension refuses new uploads but keeps the files already there.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Put, "/api/v1/files/types/model3d", saved.Headers.ETag, Body(original))).StatusCode);
        Assert.Equal("File.ExtensionNotAllowed", await (await UploadAsync(admin, "bom-node", node, "b.sldasm", kind: "model3d")).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/files/{fileId}/content"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{fileId}", fileETag)).StatusCode);
    }
}
