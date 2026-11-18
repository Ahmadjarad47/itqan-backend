using System.Net;
using System.Net.Http.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Spec 05 §7: scenarios 1–12 and rules W1–W6, M1–M5, S1–S8.</summary>
[Collection(ApiCollection.Name)]
public sealed class InventoryTests(ApiFactory factory)
{
    [Fact]
    public async Task Demo_seed_has_the_front_end_warehouses_and_cards()
    {
        using var admin = await factory.AdminClientAsync();

        var tree = await (await admin.GetAsync(U("/api/v1/warehouses"))).JsonAsync();
        var cards = await (await admin.GetAsync(U("/api/v1/materials?q=ST37-10"))).JsonAsync();
        var steel = cards.GetProperty("items")[0];
        var gas = (await (await admin.GetAsync(U("/api/v1/materials?q=GAS-MIX"))).JsonAsync()).GetProperty("items")[0];
        var gasLedger = await (await admin.GetAsync(U($"/api/v1/materials/{gas.GetProperty("id").GetGuid()}/ledger"))).JsonAsync();

        var main = tree.EnumerateArray().First(w => w.GetProperty("code").GetString() == "WH-MAIN");
        var metals = tree.EnumerateArray().First(w => w.GetProperty("code").GetString() == "WH-MET");
        Assert.Equal(0, main.GetProperty("depth").GetInt32());
        Assert.Equal(1, metals.GetProperty("depth").GetInt32());
        Assert.Equal("المستودع الرئيسي / مستودع المعادن", metals.GetProperty("path").GetString());
        Assert.Equal(6, metals.GetProperty("shelfCount").GetInt32());
        Assert.Equal(2400m, steel.GetProperty("stock").GetDecimal());
        Assert.Equal("ok", steel.GetProperty("level").GetString());
        Assert.Contains(gasLedger.GetProperty("lots").EnumerateArray(), l => l.GetProperty("expiryDate").ValueKind != System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task S1_viewers_read_and_each_permission_writes_its_own_part()
    {
        using var admin = await factory.AdminClientAsync();
        var (viewRole, _) = await CreateRoleAsync(admin, Permissions.InventoryView);
        var (manageRole, _) = await CreateRoleAsync(admin, Permissions.InventoryView, Permissions.InventoryManage);
        var (_, viewerEmail, _) = await CreateEmployeeAsync(admin, viewRole);
        var (_, managerEmail, _) = await CreateEmployeeAsync(admin, manageRole);
        using var viewer = await factory.SignedInClientAsync(viewerEmail, "First12345");
        using var manager = await factory.SignedInClientAsync(managerEmail, "First12345");
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 5, 1));

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/materials"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/stock/movements"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ReceiveAsync(viewer, material, warehouse, shelves[0], 1, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(manager, material, warehouse, shelves[0], 1, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(U("/api/v1/warehouses"), new { code = Unique("WH"), name = "x" })).StatusCode);
    }

    [Fact]
    public async Task S2_the_hierarchy_refuses_cycles_and_a_deleted_warehouse_hands_its_children_up_W2_W3()
    {
        using var admin = await factory.AdminClientAsync();
        var (top, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (middle, _, middleETag) = await WarehouseAsync(admin, shelves: 0, parentId: top);
        var (bottom, _, _) = await WarehouseAsync(admin, shelves: 0, parentId: middle);
        var topETag = await ETagOfAsync(admin, $"/api/v1/warehouses/{top}");

        var cycle = await SendAsync(admin, HttpMethod.Put, $"/api/v1/warehouses/{top}", topETag, new { code = Unique("WH"), name = "x", parentId = bottom });
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/warehouses/{middle}", middleETag);
        var bottomNow = await (await admin.GetAsync(U($"/api/v1/warehouses/{bottom}"))).JsonAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycle.StatusCode);
        Assert.Equal("Warehouse.CircularParent", await cycle.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(top, bottomNow.GetProperty("parentId").GetGuid());
    }

    [Fact]
    public async Task S3_a_shelf_range_continues_after_the_existing_codes_W5()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, _, etag) = await WarehouseAsync(admin, shelves: 2);

        var range = await SendAsync(admin, HttpMethod.Post, $"/api/v1/warehouses/{id}/shelves", etag, new { prefix = "s", count = 3 });
        var codes = (await range.JsonAsync()).GetProperty("shelves").EnumerateArray().Select(s => s.GetProperty("code").GetString());
        var duplicate = await SendAsync(admin, HttpMethod.Post, $"/api/v1/warehouses/{id}/shelves", range.Headers.ETag!, new { code = "S-01" });

        Assert.Equal(["S-01", "S-02", "S-03", "S-04", "S-05"], codes);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task S4_codes_are_suggested_and_similar_names_are_found_M1_M2()
    {
        using var admin = await factory.AdminClientAsync();
        var options = await (await admin.GetAsync(U("/api/v1/catalog-options"))).JsonAsync();
        var raw = options.EnumerateArray().Single(o => o.GetProperty("code").GetString() == "RAW").GetProperty("id").GetGuid();
        var mech = options.EnumerateArray().Single(o => o.GetProperty("code").GetString() == "MEC").GetProperty("id").GetGuid();

        var suggested = await (await admin.GetAsync(U($"/api/v1/materials/suggested-code?categoryId={raw}&natureId={mech}"))).JsonAsync();
        var similar = await (await admin.GetAsync(U($"/api/v1/materials/similar?text={Uri.EscapeDataString("صاج فولاذ 10 مم")}"))).JsonAsync();

        Assert.StartsWith("RAW-MEC-", suggested.GetProperty("code").GetString(), StringComparison.Ordinal);
        Assert.Contains(similar.EnumerateArray(), m => m.GetProperty("code").GetString() == "ST37-10");
    }

    [Fact]
    public async Task S5_opening_stock_in_two_places_M4()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);

        var (_, _, body) = await MaterialAsync(admin, "average", (warehouse, shelves[0], 10, 2), (warehouse, shelves[1], 30, 4));

        Assert.Equal(40m, body.GetProperty("stock").GetDecimal());
        Assert.Equal(3.5m, body.GetProperty("unitCost").GetDecimal()); // (20 + 120) / 40
        Assert.Equal(3.85m, body.GetProperty("sellingPrice").GetDecimal());
        Assert.Equal(2, body.GetProperty("locations").GetArrayLength());
    }

    [Theory]
    [InlineData("fifo", 35, 3)]
    [InlineData("average", 37.5, 2.5)]
    public async Task S6_issue_cost_follows_the_card_method_S4(string method, decimal issueCost, decimal unitCostAfter)
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, method, (warehouse, shelves[0], 10, 2));
        await ReceiveAsync(admin, material, warehouse, shelves[0], 10, 3);

        var issued = await (await IssueAsync(admin, material, warehouse, shelves[0], 15)).JsonAsync();
        var movement = Assert.Single(issued.GetProperty("movements").EnumerateArray());

        Assert.Equal(issueCost, Math.Round(movement.GetProperty("unitCost").GetDecimal() * 15, 2));
        Assert.Equal(unitCostAfter, issued.GetProperty("unitCost").GetDecimal());
        Assert.Equal(5m, issued.GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S7_issues_never_exceed_the_stock_and_without_a_place_take_from_the_fullest_S2()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "average", (warehouse, shelves[0], 4, 1), (warehouse, shelves[1], 9, 1));

        var tooMuch = await IssueAsync(admin, material, warehouse, shelves[0], 5);
        var anywhere = await (await IssueAsync(admin, material, null, null, 11)).JsonAsync();
        var overall = await IssueAsync(admin, material, null, null, 3);
        var after = await MaterialBodyAsync(admin, material);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooMuch.StatusCode);
        Assert.Equal("Stock.Insufficient", await tooMuch.ProblemCodeAsync());
        Assert.Equal(2, anywhere.GetProperty("movements").GetArrayLength());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overall.StatusCode);
        Assert.Equal(2m, QuantityAt(after, shelves[0]));
        Assert.Equal(0m, QuantityAt(after, shelves[1]));
    }

    [Fact]
    public async Task S8_a_transfer_moves_quantity_with_one_transfer_id_S6()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, before) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 2));

        var moved = await (await admin.PostAsJsonAsync(U("/api/v1/stock/transfers"), new
        {
            materialId = material,
            from = new { warehouseId = warehouse, shelfId = shelves[0] },
            to = new { warehouseId = warehouse, shelfId = shelves[1] },
            quantity = 4,
            date = Today,
            reference = "إعادة ترتيب",
        })).JsonAsync();
        var legs = moved.GetProperty("movements").EnumerateArray().ToList();
        var after = await MaterialBodyAsync(admin, material);

        Assert.Equal(2, legs.Count);
        Assert.Equal(legs[0].GetProperty("transferId").GetGuid(), legs[1].GetProperty("transferId").GetGuid());
        Assert.Equal(10m, after.GetProperty("stock").GetDecimal());
        Assert.Equal(4m, QuantityAt(after, shelves[1]));
        Assert.Equal(before.GetProperty("unitCost").GetDecimal(), after.GetProperty("unitCost").GetDecimal());
    }

    [Fact]
    public async Task S9_a_stock_count_records_the_difference_S5()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "average", (warehouse, shelves[0], 100, 2));

        var counted = await (await admin.PostAsJsonAsync(U("/api/v1/stock/adjustments"), new
        {
            materialId = material, warehouseId = warehouse, shelfId = shelves[0], countedQuantity = 97, date = Today, reference = "جرد سنوي",
        })).JsonAsync();
        var same = await admin.PostAsJsonAsync(U("/api/v1/stock/adjustments"), new
        {
            materialId = material, warehouseId = warehouse, shelfId = shelves[0], countedQuantity = 97, date = Today, reference = "جرد",
        });

        Assert.Equal(-3m, Assert.Single(counted.GetProperty("movements").EnumerateArray()).GetProperty("quantity").GetDecimal());
        Assert.Equal(97m, counted.GetProperty("stock").GetDecimal());
        Assert.Equal("Stock.NoDifference", await same.ProblemCodeAsync());
    }

    [Fact]
    public async Task S10_used_shelves_cards_and_options_stay_W4_M5_W6()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, materialETag, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 5, 1));
        var warehouseETag = await ETagOfAsync(admin, $"/api/v1/warehouses/{warehouse}");
        var option = (await (await admin.GetAsync(U("/api/v1/catalog-options?list=category"))).JsonAsync())
            .EnumerateArray().First(o => o.GetProperty("materialCount").GetInt32() > 0);

        var shelf = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/warehouses/{warehouse}/shelves/{shelves[0]}", warehouseETag);
        var card = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/materials/{material}", materialETag);
        var optionETag = new System.Net.Http.Headers.EntityTagHeaderValue($"\"{option.GetProperty("version").GetUInt32()}\"");
        var used = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/catalog-options/{option.GetProperty("id").GetGuid()}", optionETag);
        var emptyShelf = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/warehouses/{warehouse}/shelves/{shelves[1]}", warehouseETag);

        Assert.Equal("Shelf.HasStock", await shelf.ProblemCodeAsync());
        Assert.Equal("Material.HasMovements", await card.ProblemCodeAsync());
        Assert.Equal("CatalogOption.InUse", await used.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, emptyShelf.StatusCode);
    }

    [Fact]
    public async Task S11_concurrent_issues_never_take_the_stock_below_zero()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "average", (warehouse, shelves[0], 10, 1));

        var results = await Task.WhenAll(
            IssueAsync(admin, material, warehouse, shelves[0], 7),
            IssueAsync(admin, material, warehouse, shelves[0], 7));
        var after = await MaterialBodyAsync(admin, material);

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(3m, after.GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S12_a_stale_card_etag_is_refused_and_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, etag, body) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 5, 1));
        await ReceiveAsync(admin, material, warehouse, shelves[0], 1, 1); // the card changed since its ETag was read

        var stale = await SendAsync(admin, HttpMethod.Put, $"/api/v1/materials/{material}", etag, new
        {
            code = body.GetProperty("code").GetString(), name = "x", kind = "raw", unit = "kg", minStock = 0, maxStock = 0,
            costMethod = "fifo", marginType = "percent", marginValue = 0,
        });

        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == material && e.Entity == "inventory.materials"));
        Assert.Equal(2, await db.Set<AuditLogEntry>().CountAsync(e => e.Entity == "inventory.stock_movements"
            && db.Set<Erp101.Domain.Inventory.StockMovement>().Any(m => m.Id == e.EntityId && m.MaterialId == material)));
    }
}
