using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Bom;

/// <summary>
/// Helpers over the part 03 endpoints. Each test project gets its own code prefix (T1A2B3C-100 → children
/// T1A2B3C-1…), so suggested codes never collide between tests.
/// </summary>
internal static class BomApi
{
    public static async Task<(Guid ProjectId, Guid RootId, string Prefix, EntityTagHeaderValue ProjectETag)> CreateProjectAsync(HttpClient client)
    {
        var prefix = $"T{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var response = await client.PostAsJsonAsync(U("/api/v1/projects"), new
        {
            code = $"{prefix}-100",
            name = "مشروع شجرة",
            customer = "زبون",
            programId = (Guid?)null,
            productionQuantity = 2,
            dueDate = "2027-06-30",
            discipline = "electrical",
            description = "وصف المنتج النهائي",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), body.GetProperty("rootNodeId").GetGuid(), prefix, response.Headers.ETag!);
    }

    public static async Task<HttpResponseMessage> AddChildAsync(
        HttpClient client, Guid parentId, string? code = null, decimal quantity = 1, Guid? ownerId = null, string unit = "pcs") =>
        await client.PostAsJsonAsync(U($"/api/v1/nodes/{parentId}/children"), new
        {
            code,
            name = "مكوّن اختبار",
            description = "",
            discipline = "mechanical",
            ownerId,
            quantity,
            unit,
        });

    public static async Task<(Guid Id, string Code, EntityTagHeaderValue ETag)> AddAsync(HttpClient client, Guid parentId, decimal quantity = 1)
    {
        var response = await AddChildAsync(client, parentId, quantity: quantity);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), body.GetProperty("code").GetString()!, response.Headers.ETag!);
    }

    public static async Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, EntityTagHeaderValue etag, string code, decimal quantity = 1) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/nodes/{id}", etag, new
        {
            code,
            name = "مكوّن معدّل",
            description = "",
            discipline = "hydraulic",
            ownerId = (Guid?)null,
            quantity,
            unit = "m2",
        });

    public static async Task<HttpResponseMessage> DecideAsync(HttpClient client, Guid id, EntityTagHeaderValue etag, string? decision) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/nodes/{id}/decision", etag, new { decision });

    /// <summary>B8: a bought component costs the warehouse cards assigned to it. Assigns one fresh card priced <paramref name="unitCost"/>.</summary>
    public static async Task AssignPricedCardAsync(HttpClient client, Guid nodeId, decimal unitCost)
    {
        var (warehouse, shelves, _) = await Inventory.InventoryApi.WarehouseAsync(client);
        var (material, _, _) = await Inventory.InventoryApi.MaterialAsync(client, "fifo", (warehouse, shelves[0], 1, unitCost));
        var assigned = await SendAsync(client, HttpMethod.Put, $"/api/v1/nodes/{nodeId}/materials", await ETagOfAsync(client, $"/api/v1/nodes/{nodeId}"),
            new { materials = new[] { new { materialId = material, quantity = 1m } } });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
    }

    public static async Task<JsonElement> TreeAsync(HttpClient client, Guid projectId)
    {
        var response = await client.GetAsync(U($"/api/v1/projects/{projectId}/tree"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static JsonElement NodeByCode(JsonElement tree, string code) =>
        tree.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("code").GetString() == code);
}
