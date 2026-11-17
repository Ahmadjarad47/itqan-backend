using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.ProgramsProjects;

/// <summary>Helpers over the part 02 endpoints. Codes get a random suffix so tests never collide.</summary>
internal static class ProgramsProjectsApi
{
    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    public static async Task<(Guid Id, EntityTagHeaderValue ETag)> CreateProgramAsync(HttpClient client, string? code = null)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/programs"), new { code = code ?? Unique("PR"), name = "برنامج اختبار", description = "" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await response.JsonAsync()).GetProperty("id").GetGuid(), response.Headers.ETag!);
    }

    public static async Task<(Guid Id, string Code, EntityTagHeaderValue ETag)> CreateProjectAsync(HttpClient client, Guid? programId = null)
    {
        var code = Unique("PJ");
        var response = await client.PostAsJsonAsync(U("/api/v1/projects"), new
        {
            code,
            name = "مشروع اختبار",
            customer = "زبون",
            programId,
            productionQuantity = 2,
            dueDate = "2027-06-30",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await response.JsonAsync()).GetProperty("id").GetGuid(), code, response.Headers.ETag!);
    }

    public static async Task<HttpResponseMessage> UpdateProjectAsync(
        HttpClient client, Guid id, EntityTagHeaderValue etag, Guid? programId, string status = "planning", int quantity = 2) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/projects/{id}", etag, new
        {
            name = "مشروع اختبار",
            customer = "زبون",
            programId,
            productionQuantity = quantity,
            dueDate = "2027-06-30",
            status,
        });

    public static async Task<(Guid Id, string Code, EntityTagHeaderValue ETag)> CreateModelAsync(HttpClient client, Guid projectId, string? code = null)
    {
        var response = await client.PostAsJsonAsync(U($"/api/v1/projects/{projectId}/models"), new { code, name = "موديل اختبار", description = "" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), body.GetProperty("code").GetString()!, response.Headers.ETag!);
    }

    public static async Task<HttpResponseMessage> AddUnitsAsync(HttpClient client, Guid modelId, EntityTagHeaderValue etag, int count) =>
        await SendAsync(client, HttpMethod.Post, $"/api/v1/models/{modelId}/units", etag, new { count });

    public static string[] Serials(JsonElement model) =>
        [.. model.GetProperty("units").EnumerateArray().Select(u => u.GetProperty("serial").GetString()!)];
}
