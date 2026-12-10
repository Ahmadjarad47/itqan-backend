using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Erp101.Application.Abstractions.Office;
using Erp101.Domain.People;
using Erp101.Infrastructure.Office;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 18 §7, O1 to O3: the OnlyOffice session, the content link for the document server and its save callback.</summary>
[Collection(ApiCollection.Name)]
public sealed class OfficeTests(ApiFactory factory)
{
    private static readonly OfficeSettings Settings = new() { Enabled = true, JwtSecret = ApiFactory.OfficeSecret };

    private static OfficeTokens Tokens(DateTimeOffset? now = null) => new(Settings, new FixedTimeProvider(now ?? DateTimeOffset.UtcNow));

    private async Task<(HttpClient Admin, Guid Node)> NodeAsync()
    {
        var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        return (admin, node);
    }

    private static async Task<(JsonElement Session, string ContentToken, string CallbackToken)> SessionAsync(HttpClient client, Guid file)
    {
        var response = await client.PostAsync(U($"/api/v1/files/{file}/office/session"), null);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"session → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var body = await response.JsonAsync();
        var config = body.GetProperty("config");
        return (body, TokenOf(config.GetProperty("document").GetProperty("url").GetString()!), TokenOf(config.GetProperty("editorConfig").GetProperty("callbackUrl").GetString()!));
    }

    private static string TokenOf(string url) => Uri.UnescapeDataString(url[(url.IndexOf("?t=", StringComparison.Ordinal) + 3)..]);

    private static HttpRequestMessage Callback(Guid file, string linkToken, object body, string? bearer = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, U($"/api/v1/files/{file}/office/callback?t={Uri.EscapeDataString(linkToken)}")) { Content = JsonContent.Create(body) };
        if (bearer is not null)
        {
            request.Headers.Authorization = new("Bearer", bearer);
        }

        return request;
    }

    /// <summary>What the document server sends: status, url and the signed token over the same two.</summary>
    private static object Signed(int status, string url) => new { status, url, token = Tokens().SignEditorConfig(new { status, url }) };

    private static async Task<byte[]> ContentAsync(HttpClient client, Guid id) =>
        await (await client.GetAsync(U($"/api/v1/files/{id}/content"))).Content.ReadAsByteArrayAsync();

    [Fact]
    public async Task The_session_is_edit_for_a_caller_who_may_change_the_files_and_view_for_the_rest_O1()
    {
        var (admin, node) = await NodeAsync();
        using var editor = await PersonAsync(factory, admin, Permissions.ProjectsView, Permissions.BomEdit);
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        var (id, _, uploaded) = await UploadedAsync(admin, "bom-node", node, "تقرير.docx", Bytes(1500));
        var version = uploaded.GetProperty("version").GetUInt32();

        var asEditor = (await SessionAsync(editor.Client, id)).Session;
        var asViewer = (await SessionAsync(viewer.Client, id)).Session;

        Assert.Equal("/office", asEditor.GetProperty("documentServerUrl").GetString());
        var config = asEditor.GetProperty("config");
        var document = config.GetProperty("document");
        Assert.Equal("edit", config.GetProperty("editorConfig").GetProperty("mode").GetString());
        Assert.True(document.GetProperty("permissions").GetProperty("edit").GetBoolean());
        Assert.True(document.GetProperty("permissions").GetProperty("download").GetBoolean());
        Assert.Equal("word", config.GetProperty("documentType").GetString());
        Assert.Equal("docx", document.GetProperty("fileType").GetString());
        Assert.Equal("تقرير.docx", document.GetProperty("title").GetString());
        Assert.Equal($"{id}-{version}", document.GetProperty("key").GetString());
        Assert.Equal("ar", config.GetProperty("editorConfig").GetProperty("lang").GetString());
        Assert.StartsWith($"http://api.test/api/v1/files/{id}/office/content?t=", document.GetProperty("url").GetString());
        Assert.StartsWith($"http://api.test/api/v1/files/{id}/office/callback?t=", config.GetProperty("editorConfig").GetProperty("callbackUrl").GetString());
        Assert.Equal(editor.Id.ToString(), config.GetProperty("editorConfig").GetProperty("user").GetProperty("id").GetString());
        var view = asViewer.GetProperty("config");
        Assert.Equal("view", view.GetProperty("editorConfig").GetProperty("mode").GetString());
        Assert.False(view.GetProperty("document").GetProperty("permissions").GetProperty("edit").GetBoolean());
    }

    [Fact]
    public async Task The_config_is_signed_with_the_shared_secret_so_the_document_server_can_verify_it_O1()
    {
        var (admin, node) = await NodeAsync();
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "sheet.xlsx", Bytes(900));

        var session = (await SessionAsync(admin, id)).Session;

        var token = session.GetProperty("token").GetString()!;
        Assert.Equal(token, session.GetProperty("config").GetProperty("token").GetString());
        var validated = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ApiFactory.OfficeSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
            RequireExpirationTime = false,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        });
        Assert.True(validated.IsValid, validated.Exception?.Message);
        var jwt = (JsonWebToken)validated.SecurityToken;
        Assert.Equal("cell", jwt.GetPayloadValue<string>("documentType"));
        Assert.StartsWith($"{id}-", jwt.GetPayloadValue<JsonElement>("document").GetProperty("key").GetString());
    }

    [Fact]
    public async Task Only_office_documents_open_in_the_editor_O3()
    {
        var (admin, node) = await NodeAsync();
        var (pdf, _, _) = await UploadedAsync(admin, "bom-node", node, "plan.pdf");
        var (txt, _, _) = await UploadedAsync(admin, "bom-node", node, "pic.png");

        foreach (var file in new[] { pdf, txt })
        {
            var refused = await admin.PostAsync(U($"/api/v1/files/{file}/office/session"), null);
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Equal("File.OfficeNotAvailable", await refused.ProblemCodeAsync());
        }

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync(U($"/api/v1/files/{Guid.NewGuid()}/office/session"), null)).StatusCode);
    }

    [Fact]
    public async Task The_session_needs_the_view_permission()
    {
        var (admin, node) = await NodeAsync();
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "a.docx");

        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.PostAsync(U($"/api/v1/files/{id}/office/session"), null)).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(U($"/api/v1/files/{id}/office/session"), null)).StatusCode);
    }

    [Fact]
    public async Task The_content_link_needs_a_good_token_bound_to_the_file_and_the_purpose_O1()
    {
        var (admin, node) = await NodeAsync();
        var bytes = Bytes(1200, 3);
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "a.docx", bytes);
        var (other, _, _) = await UploadedAsync(admin, "bom-node", node, "b.docx", Bytes(300));
        var (_, contentToken, callbackToken) = await SessionAsync(admin, id);
        var (_, otherToken, _) = await SessionAsync(admin, other);
        var expired = Tokens(DateTimeOffset.UtcNow.AddHours(-11)).Issue(id, OfficePurpose.Content, Guid.NewGuid());
        using var docServer = factory.CreateClient(); // no Bearer: the document server has none

        Task<HttpResponseMessage> Get(Guid file, string? token) =>
            docServer.GetAsync(U($"/api/v1/files/{file}/office/content" + (token is null ? string.Empty : $"?t={Uri.EscapeDataString(token)}")));

        var good = await Get(id, contentToken);
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        Assert.Equal(bytes, await good.Content.ReadAsByteArrayAsync());
        foreach (var bad in new[] { await Get(id, null), await Get(id, "garbage"), await Get(id, "a.b"), await Get(id, otherToken), await Get(id, callbackToken), await Get(id, expired), await Get(id, contentToken + "x") })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
            Assert.Equal("File.OfficeTokenInvalid", await bad.ProblemCodeAsync());
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await Get(Guid.NewGuid(), contentToken)).StatusCode);
    }

    [Fact]
    public async Task A_callback_without_a_valid_onlyoffice_signature_is_refused_and_changes_nothing_O2()
    {
        var (admin, node) = await NodeAsync();
        var original = Bytes(800, 9);
        var (id, etag, _) = await UploadedAsync(admin, "bom-node", node, "a.docx", original);
        var (_, contentToken, callbackToken) = await SessionAsync(admin, id);
        const string url = "http://office.test/cache/files/forged.docx";
        factory.DocServer.Clear();
        factory.DocServer.Serve(url, Bytes(50, 1));
        using var docServer = factory.CreateClient();
        var wrongSecret = new OfficeTokens(new OfficeSettings { Enabled = true, JwtSecret = "another-secret-0123456789-abcdefghijklmn" }, TimeProvider.System);
        var body = new { status = 2, url };

        var results = new[]
        {
            await docServer.SendAsync(Callback(id, callbackToken, body)), // no signature at all
            await docServer.SendAsync(Callback(id, callbackToken, new { status = 2, url, token = "bad.jwt.token" })),
            await docServer.SendAsync(Callback(id, callbackToken, new { status = 2, url, token = wrongSecret.SignEditorConfig(body) })),
            await docServer.SendAsync(Callback(id, callbackToken, body, bearer: wrongSecret.SignEditorConfig(new { payload = body }))),
            await docServer.SendAsync(Callback(id, contentToken, Signed(2, url))), // a content token is not a callback token
            await docServer.SendAsync(Callback(id, "nonsense", Signed(2, url))),
        };

        Assert.All(results, r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
        Assert.Empty(factory.DocServer.Requests);
        Assert.Equal(original, await ContentAsync(admin, id));
        Assert.Equal(etag.Tag, (await admin.GetAsync(U($"/api/v1/files/{id}"))).Headers.ETag!.Tag);
    }

    [Fact]
    public async Task A_callback_naming_another_host_is_refused_and_the_file_is_unchanged_O2()
    {
        var (admin, node) = await NodeAsync();
        var original = Bytes(800, 4);
        var (id, etag, _) = await UploadedAsync(admin, "bom-node", node, "a.docx", original);
        var (_, _, callbackToken) = await SessionAsync(admin, id);
        factory.DocServer.Clear();
        using var docServer = factory.CreateClient();
        var foreign = new[]
        {
            "http://evil.test/cache/files/x.docx",
            "http://office.test:8080/cache/files/x.docx", // same host, other port
            "https://office.test/cache/files/x.docx", // other scheme
            "http://office.test.evil.test/cache/files/x.docx",
            "https://erp.test/other/x.docx", // the public host, outside the document server's path
            "file:///etc/passwd",
            "not a url",
        };

        foreach (var url in foreign)
        {
            factory.DocServer.Serve(url, Bytes(77, 2));
            var response = await docServer.SendAsync(Callback(id, callbackToken, Signed(2, url)));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(1, (await response.JsonAsync()).GetProperty("error").GetInt32());
        }

        Assert.Empty(factory.DocServer.Requests); // refused before any request was made
        Assert.Equal(original, await ContentAsync(admin, id));
        Assert.Equal(etag.Tag, (await admin.GetAsync(U($"/api/v1/files/{id}"))).Headers.ETag!.Tag);
    }

    [Fact]
    public async Task A_save_from_the_document_server_replaces_the_file_and_changes_its_version_O2_O3()
    {
        var (admin, node) = await NodeAsync();
        var (id, etag, uploaded) = await UploadedAsync(admin, "bom-node", node, "تقرير.docx", Bytes(800, 4));
        var (_, _, callbackToken) = await SessionAsync(admin, id);
        var edited = Bytes(1700, 11);
        const string url = "http://office.test/cache/files/data/abc/output.docx?md5=1";
        factory.DocServer.Clear();
        factory.DocServer.Serve(url, edited);
        using var docServer = factory.CreateClient();

        var response = await docServer.SendAsync(Callback(id, callbackToken, Signed(2, url)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await response.JsonAsync()).GetProperty("error").GetInt32());
        Assert.Equal(edited, await ContentAsync(admin, id));
        var after = await admin.GetAsync(U($"/api/v1/files/{id}"));
        var body = await after.JsonAsync();
        Assert.NotEqual(etag.Tag, after.Headers.ETag!.Tag);
        Assert.NotEqual(uploaded.GetProperty("version").GetUInt32(), body.GetProperty("version").GetUInt32());
        Assert.Equal(1700, body.GetProperty("size").GetInt64());
        Assert.Equal("تقرير.docx", body.GetProperty("fileName").GetString()); // O3
        Assert.Equal(uploaded.GetProperty("kind").GetString(), body.GetProperty("kind").GetString());
        // The next session opens a new editing key, so the document server does not reuse its old copy.
        var key = (await SessionAsync(admin, id)).Session.GetProperty("config").GetProperty("document").GetProperty("key").GetString();
        Assert.Equal($"{id}-{body.GetProperty("version").GetUInt32()}", key);
    }

    [Fact]
    public async Task The_document_servers_public_address_is_fetched_from_its_internal_one_and_the_bearer_header_works_O2()
    {
        var (admin, node) = await NodeAsync();
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "sheet.xlsx", Bytes(500));
        var (_, _, callbackToken) = await SessionAsync(admin, id);
        var edited = Bytes(640, 21);
        factory.DocServer.Clear();
        factory.DocServer.Serve("http://office.test/cache/files/data/q/out.xlsx?x=1", edited);
        using var docServer = factory.CreateClient();
        var signed = new { status = 6, url = "https://erp.test/office/cache/files/data/q/out.xlsx?x=1" };

        // The header's token wraps the body under "payload"; the body itself carries no signature.
        var response = await docServer.SendAsync(Callback(id, callbackToken, signed, bearer: Tokens().SignEditorConfig(new { payload = signed })));

        Assert.Equal(0, (await response.JsonAsync()).GetProperty("error").GetInt32());
        Assert.Equal([new Uri("http://office.test/cache/files/data/q/out.xlsx?x=1")], factory.DocServer.Requests);
        Assert.Equal(edited, await ContentAsync(admin, id));
    }

    [Fact]
    public async Task Other_statuses_only_answer_error_0_and_a_failed_download_answers_error_1_O2()
    {
        var (admin, node) = await NodeAsync();
        var original = Bytes(400, 5);
        var (id, etag, _) = await UploadedAsync(admin, "bom-node", node, "a.docx", original);
        var (_, _, callbackToken) = await SessionAsync(admin, id);
        factory.DocServer.Clear();
        using var docServer = factory.CreateClient();

        foreach (var status in new[] { 1, 3, 4, 7 })
        {
            var response = await docServer.SendAsync(Callback(id, callbackToken, Signed(status, "http://evil.test/x.docx")));
            Assert.Equal(0, (await response.JsonAsync()).GetProperty("error").GetInt32());
        }

        // The document server answers 404 for this one.
        var failed = await docServer.SendAsync(Callback(id, callbackToken, Signed(2, "http://office.test/cache/files/nothing.docx")));
        Assert.Equal(1, (await failed.JsonAsync()).GetProperty("error").GetInt32());
        Assert.Equal(original, await ContentAsync(admin, id));
        Assert.Equal(etag.Tag, (await admin.GetAsync(U($"/api/v1/files/{id}"))).Headers.ETag!.Tag);
    }

    [Fact]
    public async Task A_saved_file_over_the_size_limit_is_refused_O3()
    {
        var (admin, node) = await NodeAsync();
        var original = Bytes(400, 6);
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "a.docx", original);
        var (_, _, callbackToken) = await SessionAsync(admin, id);
        const string url = "http://office.test/cache/files/huge.docx";
        factory.DocServer.Clear();
        factory.DocServer.Serve(url, new byte[(50 * 1024 * 1024) + 1]);
        using var docServer = factory.CreateClient();

        var response = await docServer.SendAsync(Callback(id, callbackToken, Signed(2, url)));

        Assert.Equal(1, (await response.JsonAsync()).GetProperty("error").GetInt32());
        Assert.Equal(original, await ContentAsync(admin, id));
    }
}
