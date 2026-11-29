using System.Net;
using System.Net.Http.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Security: dates, sources, precision and sizes the stock and product endpoints must refuse.</summary>
[Collection(ApiCollection.Name)]
public sealed class LedgerSecurityTests(ApiFactory factory)
{
    private static string Day(int offset) =>
        DateTime.UtcNow.AddDays(offset).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(2, 1, "invoice", HttpStatusCode.BadRequest)] // future date
    [InlineData(0, 1, "supply", HttpStatusCode.BadRequest)] // server-only source
    [InlineData(0, 1, "opening", HttpStatusCode.BadRequest)]
    [InlineData(0, 1.23456, "invoice", HttpStatusCode.BadRequest)] // more decimals than the column keeps
    [InlineData(0, 100000000, "invoice", HttpStatusCode.BadRequest)] // above the limit
    [InlineData(0, 1.2345, "invoice", HttpStatusCode.OK)]
    public async Task A_receipt_is_checked(int days, double quantity, string source, HttpStatusCode expected)
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin);

        var response = await admin.PostAsJsonAsync(U("/api/v1/stock/receipts"), new
        {
            materialId = material, warehouseId = warehouse, quantity = (decimal)quantity, unitCost = 2, date = Day(days), source, documentNo = "INV-S",
        });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task An_issue_dated_before_the_stock_arrived_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, opening: (warehouse, null, 10, 3));

        var response = await admin.PostAsJsonAsync(U("/api/v1/stock/issues"), new
        {
            materialId = material, type = "issue", warehouseId = warehouse, quantity = 1, date = Day(-30), reference = "backdated",
        });

        Assert.Equal("Stock.InsufficientAsOf", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task A_component_quantity_that_multiplies_past_the_limit_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root, quantity: 100_000);

        var response = await admin.PostAsJsonAsync(U($"/api/v1/nodes/{node}/children"), new
        {
            name = "too many", discipline = "mechanical", quantity = 100_000, unit = "pcs",
        });

        Assert.Equal("BomNode.QuantityTooLarge", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task A_huge_page_number_is_an_empty_page_not_an_error()
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U("/api/v1/materials?page=2147483647&pageSize=200"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_paper_number_cannot_block_the_system_numbering()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin);
        var year = DateTime.UtcNow.Year;
        object Request(string origin, string? number) => new
        {
            origin, number, requester = "numbering", requestDate = Day(0), dueDate = Day(1), warehouseId = warehouse,
            lines = new[] { new { materialId = material, quantity = 1 } },
        };

        var paper = await admin.PostAsJsonAsync(U("/api/v1/requisitions"), Request("paper", $"MR-{year}-2147483647"));
        var system = await admin.PostAsJsonAsync(U("/api/v1/requisitions"), Request("system", null));

        Assert.Equal(HttpStatusCode.Created, paper.StatusCode);
        Assert.Equal(HttpStatusCode.Created, system.StatusCode);
        Assert.StartsWith($"MR-{year}-", (await system.JsonAsync()).GetProperty("number").GetString()!, StringComparison.Ordinal);
        Assert.DoesNotContain("--", (await system.JsonAsync()).GetProperty("number").GetString()!, StringComparison.Ordinal);
    }
}
