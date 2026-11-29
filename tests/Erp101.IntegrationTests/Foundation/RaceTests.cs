using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>
/// Security: a check and the write that depends on it cannot be separated. Each test holds the lock the request needs, changes
/// the data the way the other request would, commits, and checks that the request saw the change.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class RaceTests(ApiFactory factory)
{
    private const string Delete = "SET is_deleted = true, deleted_at = now()";

    [Fact]
    public async Task A_receipt_into_a_warehouse_being_deleted_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (material, _, _) = await MaterialAsync(admin);
        await using var deleting = await HeldLock.RowAsync(factory, "inventory.warehouses", warehouse);

        var receipt = ReceiveAsync(admin, material, warehouse, null, 5, 1);
        await HeldLock.AssertBlocksAsync(receipt);
        await deleting.ExecuteAsync("UPDATE inventory.warehouses " + Delete + " WHERE id = @p0", warehouse);
        await deleting.CommitAsync();

        Assert.Equal("Stock.InvalidLocation", await (await receipt).ProblemCodeAsync());
        Assert.Equal(0m, (await MaterialBodyAsync(admin, material)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task A_requisition_for_a_card_being_deleted_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (material, _, _) = await MaterialAsync(admin);
        await using var deleting = await HeldLock.RowAsync(factory, "inventory.materials", material);

        var create = admin.PostAsJsonAsync(U("/api/v1/requisitions"), new
        {
            origin = "system", requester = "race", requestDate = "2026-01-01", dueDate = "2026-01-02", warehouseId = warehouse,
            lines = new[] { new { materialId = material, quantity = 1 } },
        });
        await HeldLock.AssertBlocksAsync(create);
        await deleting.ExecuteAsync("UPDATE inventory.materials " + Delete + " WHERE id = @p0", material);
        await deleting.CommitAsync();

        Assert.Equal("Requisition.MaterialNotFound", await (await create).ProblemCodeAsync());
    }

    [Fact]
    public async Task A_move_in_the_warehouse_tree_waits_for_the_other_and_sees_the_cycle()
    {
        using var admin = await factory.AdminClientAsync();
        var (first, _, firstTag) = await WarehouseAsync(admin, shelves: 0);
        var (second, _, _) = await WarehouseAsync(admin, shelves: 0);
        await using var other = await HeldLock.AdvisoryAsync(factory, "inventory:warehouse-tree", null);
        var body = await (await admin.GetAsync(U($"/api/v1/warehouses/{first}"))).JsonAsync();

        var move = SendAsync(admin, HttpMethod.Put, $"/api/v1/warehouses/{first}", firstTag,
            new { code = body.GetProperty("code").GetString(), name = "moved", address = "", phones = "", parentId = second });
        await HeldLock.AssertBlocksAsync(move);
        await other.ExecuteAsync("UPDATE inventory.warehouses SET parent_id = @p1 WHERE id = @p0", second, first);
        await other.CommitAsync();

        Assert.Equal("Warehouse.CircularParent", await (await move).ProblemCodeAsync());
    }

    [Fact]
    public async Task The_last_administrator_survives_two_deactivations_at_once()
    {
        using var admin = await factory.AdminClientAsync();
        var employees = await (await admin.GetAsync(U("/api/v1/employees?pageSize=200"))).JsonAsync();
        await using var other = await HeldLock.AdvisoryAsync(factory, "people:administrators", null);
        var list = employees.TryGetProperty("items", out var items) ? items : employees;
        var someone = list.EnumerateArray().Last(e => e.GetProperty("isActive").GetBoolean() && e.GetProperty("email").GetString() != ApiFactory.AdminEmail);
        var id = someone.GetProperty("id").GetGuid();
        var tag = await ETagOfAsync(admin, $"/api/v1/employees/{id}");

        var deactivate = SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/deactivate", tag);
        await HeldLock.AssertBlocksAsync(deactivate);
        await other.CommitAsync();

        Assert.Equal(HttpStatusCode.OK, (await deactivate).StatusCode);
        var restored = await ETagOfAsync(admin, $"/api/v1/employees/{id}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/activate", restored)).StatusCode);
    }

    [Fact]
    public async Task A_card_awaited_by_an_open_purchase_cannot_be_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, warehouseTag) = await WarehouseAsync(admin, shelves: 0);
        var (material, materialTag, _) = await MaterialAsync(admin);
        var purchase = await admin.PostAsJsonAsync(U("/api/v1/purchases"),
            new { title = "refill", materialId = material, warehouseId = warehouse, quantity = 5, unit = "kg", priority = "normal" });
        Assert.Equal(HttpStatusCode.Created, purchase.StatusCode);

        var card = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/materials/{material}", materialTag);
        var store = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/warehouses/{warehouse}", warehouseTag);

        Assert.Equal("Material.InUseByPurchase", await card.ProblemCodeAsync());
        Assert.Equal("Warehouse.AwaitedByPurchase", await store.ProblemCodeAsync());
    }
}
