using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Production;

/// <summary>Helpers over the part 04 endpoints.</summary>
internal static class ProductionApi
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>A component decided as make, under a fresh project's root (the root itself is make too).</summary>
    public static async Task<(Guid ProjectId, Guid RootId, Guid NodeId)> MakeComponentAsync(HttpClient client)
    {
        var (projectId, rootId, _, _) = await CreateProjectAsync(client);
        var (nodeId, _, etag) = await Bom.BomApi.AddAsync(client, rootId);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(client, nodeId, etag, "make")).StatusCode);
        return (projectId, rootId, nodeId);
    }

    public static async Task<HttpResponseMessage> AddOperationAsync(HttpClient client, Guid nodeId, object? body = null) =>
        await client.PostAsJsonAsync(U($"/api/v1/nodes/{nodeId}/operations"), body ?? new { });

    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> AddOpAsync(HttpClient client, Guid nodeId, object? body = null)
    {
        var response = await AddOperationAsync(client, nodeId, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.JsonAsync();
        return (json.GetProperty("id").GetGuid(), response.Headers.ETag!, json);
    }

    public static async Task<HttpResponseMessage> CompleteAsync(HttpClient client, Guid id, EntityTagHeaderValue etag, bool completed = true) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/operations/{id}/completion", etag, new { completed });

    /// <summary>The whole plan of <paramref name="operation"/> with inputs replaced.</summary>
    public static async Task<HttpResponseMessage> UpdateInputsAsync(
        HttpClient client, JsonElement operation, EntityTagHeaderValue etag, params object[] inputs) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/operations/{operation.GetProperty("id").GetGuid()}", etag, new
        {
            sequence = operation.GetProperty("sequence").GetInt32(),
            name = operation.GetProperty("name").GetString(),
            description = "",
            location = "internal",
            workstationId = (Guid?)null,
            departmentId = (Guid?)null,
            companyHourlyRate = 0,
            subcontractor = "",
            externalUnitCost = 0,
            earliestStart = operation.GetProperty("earliestStart").GetString(),
            latestFinish = operation.GetProperty("latestFinish").GetString(),
            plannedHours = 8,
            setupMinutes = 15,
            runMinutesPerUnit = 30,
            instructions = "",
            inputs,
        });

    public static async Task<JsonElement> GetOperationAsync(HttpClient client, Guid id)
    {
        var response = await client.GetAsync(U($"/api/v1/operations/{id}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static async Task<JsonElement> PoolAsync(HttpClient client, Guid projectId, string? state = null)
    {
        var response = await client.GetAsync(U($"/api/v1/production/pool?projectId={projectId}" + (state is null ? "" : $"&state={state}")));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
