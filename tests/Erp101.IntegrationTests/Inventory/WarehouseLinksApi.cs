using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Helpers over the part 05b endpoints.</summary>
internal static class WarehouseLinksApi
{
    /// <summary>A card of the given kind (raw, consumable, purchased), optionally with stock on one place.</summary>
    public static async Task<Guid> CardAsync(HttpClient client, string kind, Guid? warehouse = null, Guid? shelf = null, decimal quantity = 0)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/materials"), new
        {
            code = Unique("CRD"),
            name = $"بطاقة {Guid.NewGuid():N}",
            kind,
            unit = "pcs",
            costMethod = "average",
            unitCost = 2,
            opening = quantity > 0 ? new[] { new { warehouseId = warehouse, shelfId = shelf, quantity, unitCost = 2m } } : [],
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    public static async Task<HttpResponseMessage> RequisitionAsync(
        HttpClient client, string origin = "system", string? number = null, string? dueDate = null, Guid? warehouseId = null, params (Guid Material, decimal Quantity)[] lines) =>
        await client.PostAsJsonAsync(U("/api/v1/requisitions"), new
        {
            origin,
            number,
            requester = "قسم الاختبار",
            requestDate = DateTime.UtcNow.AddDays(-3).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            dueDate = dueDate ?? Today,
            warehouseId,
            lines = lines.Select(l => new { materialId = l.Material, quantity = l.Quantity }),
        });

    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> CreatedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    public static async Task<HttpResponseMessage> StatusAsync(HttpClient client, Guid id, EntityTagHeaderValue etag, string status) =>
        await SendAsync(client, HttpMethod.Put, $"/api/v1/requisitions/{id}/status", etag, new { status });
}
