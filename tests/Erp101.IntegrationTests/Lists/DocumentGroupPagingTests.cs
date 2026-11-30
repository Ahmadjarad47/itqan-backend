using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The receipt documents a page at a time: the page is found among the newest movements, its figures over all of them.</summary>
[Collection(ApiCollection.Name)]
public sealed class DocumentGroupPagingTests(ApiFactory factory)
{
    [Fact]
    public async Task Every_page_continues_the_last_and_a_document_over_several_days_is_added_up_whole()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin);
        var tag = Unique("DOC");
        // «long» starts nine days ago and gets its last line today, so it belongs first; the others in between by their dates.
        await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-long", -9, 1);
        await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-b", -2, 2);
        await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-c", -3, 3);
        await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-a", -3, 4);
        await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-old", -8, 5);
        for (var i = 0; i < 6; i++)
        {
            await LineAsync(admin, material, warehouse, shelves[0], $"{tag}-long", 0, 10);
        }

        var whole = await PageAsync(admin, material, 1, 200);
        var paged = new List<JsonElement>();
        for (var page = 1; page <= 3; page++)
        {
            var response = await PageAsync(admin, material, page, 2);
            Assert.Equal(5, response.GetProperty("total").GetInt32());
            paged.AddRange(Items(response));
        }

        var past = await PageAsync(admin, material, 4, 2);

        Assert.Equal(
            [$"{tag}-long", $"{tag}-b", $"{tag}-a", $"{tag}-c", $"{tag}-old"],
            paged.Select(g => g.GetProperty("documentNo").GetString()));
        Assert.Equal(Items(whole).Select(g => g.GetRawText()), paged.Select(g => g.GetRawText()));
        Assert.Equal((7, 61m), (paged[0].GetProperty("count").GetInt32(), paged[0].GetProperty("inQuantity").GetDecimal()));
        Assert.Empty(Items(past));
        Assert.Equal(5, past.GetProperty("total").GetInt32());
    }

    private static async Task LineAsync(HttpClient client, Guid material, Guid warehouse, Guid shelf, string document, int day, decimal quantity)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/stock/receipts"), new
        {
            materialId = material,
            warehouseId = warehouse,
            shelfId = shelf,
            quantity,
            unitCost = 2,
            date = DateTime.UtcNow.AddDays(day).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            source = "invoice",
            documentNo = document,
        });
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task<JsonElement> PageAsync(HttpClient client, Guid material, int page, int pageSize)
    {
        var response = await client.GetAsync(
            U($"/api/v1/stock/movements/groups?by=document&type=receipt&materialId={material}&page={page}&pageSize={pageSize}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];
}
