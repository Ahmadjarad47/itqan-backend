using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Helpers over the part 05 endpoints. Codes get a random suffix so tests never collide.</summary>
internal static class InventoryApi
{
    public static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    /// <summary>A fresh warehouse with <paramref name="shelves"/> shelves S-01…; returns its id, shelf ids by code order, and ETag.</summary>
    public static async Task<(Guid Id, Guid[] Shelves, EntityTagHeaderValue ETag)> WarehouseAsync(HttpClient client, int shelves = 2, Guid? parentId = null)
    {
        var created = await client.PostAsJsonAsync(U("/api/v1/warehouses"), new { code = Unique("WH"), name = "مستودع اختبار", parentId });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.JsonAsync()).GetProperty("id").GetGuid();
        if (shelves == 0)
        {
            return (id, [], created.Headers.ETag!);
        }

        var withShelves = await SendAsync(client, HttpMethod.Post, $"/api/v1/warehouses/{id}/shelves", created.Headers.ETag!, new { prefix = "S", count = shelves });
        Assert.Equal(HttpStatusCode.OK, withShelves.StatusCode);
        var body = await withShelves.JsonAsync();
        return (id, [.. body.GetProperty("shelves").EnumerateArray().Select(s => s.GetProperty("id").GetGuid())], withShelves.Headers.ETag!);
    }

    /// <summary>A card with opening stock (each item: warehouse, shelf, quantity, unit cost).</summary>
    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> MaterialAsync(
        HttpClient client, string method = "fifo", params (Guid Warehouse, Guid? Shelf, decimal Quantity, decimal UnitCost)[] opening)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/materials"), new
        {
            code = Unique("MAT"),
            name = $"مادة اختبار {Guid.NewGuid():N}",
            kind = "raw",
            unit = "kg",
            minStock = 0,
            maxStock = 0,
            costMethod = method,
            marginType = "percent",
            marginValue = 10,
            opening = opening.Select(o => new { warehouseId = o.Warehouse, shelfId = o.Shelf, quantity = o.Quantity, unitCost = o.UnitCost }),
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    public static async Task<HttpResponseMessage> ReceiveAsync(HttpClient client, Guid material, Guid warehouse, Guid? shelf, decimal quantity, decimal unitCost) =>
        await client.PostAsJsonAsync(U("/api/v1/stock/receipts"), new
        {
            materialId = material, warehouseId = warehouse, shelfId = shelf, quantity, unitCost, date = Today, source = "invoice", documentNo = "INV-T",
        });

    public static async Task<HttpResponseMessage> IssueAsync(HttpClient client, Guid material, Guid? warehouse, Guid? shelf, decimal quantity) =>
        await client.PostAsJsonAsync(U("/api/v1/stock/issues"), new
        {
            materialId = material, type = "issue", warehouseId = warehouse, shelfId = shelf, quantity, date = Today, reference = "صرف اختبار",
        });

    public static async Task<JsonElement> MaterialBodyAsync(HttpClient client, Guid id) =>
        await (await client.GetAsync(U($"/api/v1/materials/{id}"))).JsonAsync();

    public static decimal QuantityAt(JsonElement material, Guid shelf) =>
        material.GetProperty("locations").EnumerateArray().Single(l => l.GetProperty("shelfId").GetGuid() == shelf).GetProperty("quantity").GetDecimal();
}
