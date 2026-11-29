using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>What the product cards screen needs from the server: filtered and sorted pages, and totals over every card.</summary>
[Collection(ApiCollection.Name)]
public sealed class MaterialListTests(ApiFactory factory)
{
    [Theory]
    [InlineData("view=summary")]
    [InlineData("view=full")]
    public async Task Cards_are_sorted_by_name_stock_or_value_on_the_server(string view)
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var tag = Unique("SRT");
        // code order 1,2,3; name order 3,1,2; stock order 2 (30),1 (20),3 (10); value order 3 (10x9),2 (30x2),1 (20x1)
        await CardAsync(admin, $"{tag}-1", "ب", (warehouse, shelves[0], 20, 1));
        await CardAsync(admin, $"{tag}-2", "ت", (warehouse, shelves[0], 30, 2));
        await CardAsync(admin, $"{tag}-3", "ا", (warehouse, shelves[0], 10, 9));

        async Task<string> Order(string sort) => string.Join(",",
            (await ItemsAsync(admin, $"/api/v1/materials?q={tag}&{view}&sort={sort}")).Select(m => m.GetProperty("code").GetString()![^1..]));

        Assert.Equal("1,2,3", await Order("code"));
        Assert.Equal("3,2,1", await Order("-code"));
        Assert.Equal("3,1,2", await Order("name"));
        Assert.Equal("2,1,3", await Order("-stock"));
        Assert.Equal("3,2,1", await Order("-value"));
    }

    [Fact]
    public async Task Cards_are_filtered_by_nature_and_searched_in_their_notes()
    {
        using var admin = await factory.AdminClientAsync();
        var options = await (await admin.GetAsync(U("/api/v1/catalog-options?list=nature"))).JsonAsync();
        var nature = options[0].GetProperty("id").GetGuid();
        var tag = Unique("NTR");
        await CardAsync(admin, $"{tag}-1", "مادة", natureId: nature, notes: $"ملاحظة {tag}-secret");
        await CardAsync(admin, $"{tag}-2", "مادة");

        var byNature = await ItemsAsync(admin, $"/api/v1/materials?q={tag}&natureId={nature}");
        var byNotes = await ItemsAsync(admin, $"/api/v1/materials?q={tag}-secret");

        Assert.Equal([$"{tag}-1"], byNature.Select(m => m.GetProperty("code").GetString()!));
        Assert.Equal([$"{tag}-1"], byNotes.Select(m => m.GetProperty("code").GetString()!));
    }

    [Fact]
    public async Task The_summary_counts_every_card_like_the_straightforward_definition()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var tag = Unique("SUM");
        await CardAsync(admin, $"{tag}-empty", "م", min: 5);
        await CardAsync(admin, $"{tag}-low", "م", (warehouse, shelves[0], 2, 3), min: 5);
        await CardAsync(admin, $"{tag}-over", "م", (warehouse, shelves[0], 20, 2), max: 10);
        await CardAsync(admin, $"{tag}-zero", "م");

        var summary = await (await admin.GetAsync(U("/api/v1/materials/summary"))).JsonAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cards = await db.Materials.AsNoTracking().Include(m => m.Locations).ToListAsync();
        Assert.Equal(cards.Count, summary.GetProperty("cards").GetInt32());
        Assert.Equal(Math.Round(cards.Sum(m => m.Stock * m.UnitCost), 2), summary.GetProperty("stockValue").GetDecimal());
        Assert.Equal(cards.Count(m => m.MinStock > 0 && m.Stock < m.MinStock), summary.GetProperty("belowMinimum").GetInt32());
        Assert.Equal(cards.Count(m => m.MaxStock > 0 && m.Stock > m.MaxStock), summary.GetProperty("aboveMaximum").GetInt32());
        Assert.Equal(cards.Count(m => m.Stock <= 0), summary.GetProperty("zeroStock").GetInt32());

        var usage = summary.GetProperty("optionUsage").EnumerateArray()
            .ToDictionary(u => u.GetProperty("optionId").GetGuid(), u => u.GetProperty("cards").GetInt32());
        var expected = cards.SelectMany(m => new[] { m.CategoryId, m.NatureId }).OfType<Guid>().GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(expected.OrderBy(p => p.Key), usage.OrderBy(p => p.Key));

        // and it follows the next change
        await CardAsync(admin, $"{tag}-more", "م");
        var after = await (await admin.GetAsync(U("/api/v1/materials/summary"))).JsonAsync();
        Assert.Equal(cards.Count + 1, after.GetProperty("cards").GetInt32());
    }

    [Fact]
    public async Task An_unknown_sort_is_400()
    {
        using var admin = await factory.AdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/materials?sort=secret"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/materials?view=full&sort=secret"))).StatusCode);
    }

    private static async Task<List<JsonElement>> ItemsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await response.JsonAsync()).GetProperty("items").EnumerateArray()];
    }

    private static async Task CardAsync(
        HttpClient client, string code, string name, (Guid Warehouse, Guid Shelf, int Quantity, int UnitCost)? stock = null,
        int min = 0, int max = 0, Guid? natureId = null, string notes = "")
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/materials"), new
        {
            code,
            name = $"{name} {Guid.NewGuid():N}",
            kind = "raw",
            unit = "kg",
            minStock = min,
            maxStock = max,
            natureId,
            notes,
            costMethod = "fifo",
            marginType = "percent",
            marginValue = 10,
            opening = stock is { } s ? new[] { new { warehouseId = s.Warehouse, shelfId = s.Shelf, quantity = s.Quantity, unitCost = s.UnitCost } } : [],
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
