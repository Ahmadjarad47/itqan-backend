using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Helpers over the part 19 endpoints (templates and production copies).</summary>
internal static class ProductionCopyApi
{
    public static string NewPrefix() => $"P{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    public static Task<HttpResponseMessage> CopyAsync(
        HttpClient client, Guid templateId, string code, string name = "نسخة إنتاج", int quantity = 3, string dueDate = "2027-09-30") =>
        client.PostAsJsonAsync(U($"/api/v1/projects/{templateId}/production-copies"), new { code, name, productionQuantity = quantity, dueDate });

    /// <summary>Copies the template under a fresh prefix and expects 201. <c>Code</c> is the copy's project code.</summary>
    public static async Task<(Guid ProjectId, string Code, string Prefix, JsonElement Body)> CopiedAsync(HttpClient client, Guid templateId)
    {
        var prefix = NewPrefix();
        var code = $"{prefix}-100";
        var response = await CopyAsync(client, templateId, code);
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"copy → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), code, prefix, body);
    }

    public static async Task<Guid> NodeIdByCodeAsync(HttpClient client, Guid projectId, string code) =>
        NodeByCode(await TreeAsync(client, projectId), code).GetProperty("id").GetGuid();

    public static async Task<JsonElement> NodeAsync(HttpClient client, Guid id)
    {
        var response = await client.GetAsync(U($"/api/v1/nodes/{id}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static async Task<JsonElement> VersionsAsync(HttpClient client, Guid nodeId) =>
        await (await client.GetAsync(U($"/api/v1/nodes/{nodeId}/versions"))).JsonAsync();
}
