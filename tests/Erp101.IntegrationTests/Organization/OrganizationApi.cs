using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Small helpers over the part 01 endpoints, so scenarios read like the spec.</summary>
internal static class OrganizationApi
{
    public const string RefreshCookie = "erp101_refresh";

    public static Uri U(string path) => new(path, UriKind.Relative);

    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    public static async Task<Guid> AnyDepartmentIdAsync(HttpClient admin)
    {
        var list = await (await admin.GetAsync(U("/api/v1/departments"))).JsonAsync();
        return list[0].GetProperty("id").GetGuid();
    }

    /// <summary>Creates a fresh employee (unique email) with the given role; the admin-chosen password must be changed.</summary>
    public static async Task<(Guid Id, string Email, EntityTagHeaderValue ETag)> CreateEmployeeAsync(
        HttpClient admin, Guid roleId, string password = "First12345", string? withEmail = null)
    {
        var email = withEmail ?? $"t-{Guid.NewGuid():N}@factory.example";
        var response = await admin.PostAsJsonAsync(U("/api/v1/employees"), new
        {
            name = "موظف اختبار",
            title = "فني",
            email,
            departmentId = await AnyDepartmentIdAsync(admin),
            roleId,
            password,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), email, response.Headers.ETag!);
    }

    public static async Task<(Guid Id, EntityTagHeaderValue ETag)> CreateRoleAsync(HttpClient admin, params string[] permissions)
    {
        var created = await admin.PostAsJsonAsync(U("/api/v1/roles"), new
        {
            name = $"دور اختبار {Guid.NewGuid():N}"[..40],
            description = "",
            color = "#33658a",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.JsonAsync()).GetProperty("id").GetGuid();

        var set = await SendAsync(admin, HttpMethod.Put, $"/api/v1/roles/{id}/permissions", created.Headers.ETag, new { permissions });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        return (id, set.Headers.ETag!);
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        await client.PostAsJsonAsync(U("/api/v1/auth/login"), new { email, password });

    public static HttpClient WithBearer(this HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    /// <summary>The refresh token from Set-Cookie (TestServer is http, so the Secure cookie is read by hand).</summary>
    public static string RefreshTokenFrom(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(RefreshCookie + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", header, StringComparison.OrdinalIgnoreCase);
        return header[(RefreshCookie.Length + 1)..header.IndexOf(';', StringComparison.Ordinal)];
    }

    public static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, U("/api/v1/auth/refresh"));
        request.Headers.Add("Cookie", $"{RefreshCookie}={refreshToken}");
        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string path, EntityTagHeaderValue? etag, object? body = null)
    {
        using var request = new HttpRequestMessage(method, U(path));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (etag is not null)
        {
            request.Headers.IfMatch.Add(etag);
        }

        return await client.SendAsync(request);
    }

    public static async Task<EntityTagHeaderValue> ETagOfAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(U(path));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response.Headers.ETag!;
    }

    public static async Task<string?> ProblemCodeAsync(this HttpResponseMessage response) =>
        (await Problem.ReadAsync(response)).Code;
}
