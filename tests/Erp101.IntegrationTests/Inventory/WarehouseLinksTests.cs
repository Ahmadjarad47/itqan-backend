using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Inventory.WarehouseLinksApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;

namespace Erp101.IntegrationTests.Inventory;

/// <summary>Spec 05b §7: requisitions (Q1–Q8), the production link (P1–P7) and the reports (T1–T6).</summary>
[Collection(ApiCollection.Name)]
public sealed class WarehouseLinksTests(ApiFactory factory)
{
    [Fact]
    public async Task S1_requisition_numbers_Q1()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var card = await CardAsync(admin, "raw", warehouse, shelves[0], 10);
        var paperNumber = Unique("P");

        var (_, _, system) = await CreatedAsync(await RequisitionAsync(admin, lines: (card, 1)));
        var paperWithout = await RequisitionAsync(admin, "paper", lines: (card, 1));
        var paper = await RequisitionAsync(admin, "paper", paperNumber, lines: (card, 1));
        var duplicate = await RequisitionAsync(admin, "paper", paperNumber, lines: (card, 1));

        Assert.Matches(@"^MR-\d{4}-\d{3}$", system.GetProperty("number").GetString());
        Assert.Equal("new", system.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, paperWithout.StatusCode);
        Assert.Equal(HttpStatusCode.Created, paper.StatusCode);
        Assert.Equal("Requisition.NumberTaken", await duplicate.ProblemCodeAsync());
    }

    [Fact]
    public async Task S2_status_steps_and_closed_requisitions_Q3_Q4()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var card = await CardAsync(admin, "raw", warehouse, shelves[0], 10);
        var (id, etag, _) = await CreatedAsync(await RequisitionAsync(admin, lines: (card, 1)));

        var direct = await StatusAsync(admin, id, etag, "delivered");
        var preparing = await StatusAsync(admin, id, etag, "preparing");
        var ready = await StatusAsync(admin, id, preparing.Headers.ETag!, "ready");
        var back = await StatusAsync(admin, id, ready.Headers.ETag!, "preparing");
        var cancelled = await StatusAsync(admin, id, back.Headers.ETag!, "cancelled");
        var afterCancel = await StatusAsync(admin, id, cancelled.Headers.ETag!, "new");

        Assert.Equal("Requisition.InvalidStatus", await direct.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        Assert.Equal("cancelled", (await cancelled.JsonAsync()).GetProperty("status").GetString());
        Assert.Equal("Requisition.Closed", await afterCancel.ProblemCodeAsync());
    }

    [Fact]
    public async Task S3_issuing_records_numbered_movements_and_delivers_all_or_nothing_Q6_Q7()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var a = await CardAsync(admin, "raw", warehouse, shelves[0], 10);
        var b = await CardAsync(admin, "consumable", warehouse, shelves[1], 5);
        var (id, etag, body) = await CreatedAsync(await RequisitionAsync(admin, warehouseId: warehouse, lines: [(a, 4), (b, 5)]));
        var lines = body.GetProperty("lines").EnumerateArray().ToList();
        var lineA = lines.Single(l => l.GetProperty("materialId").GetGuid() == a);
        var lineB = lines.Single(l => l.GetProperty("materialId").GetGuid() == b);

        Assert.Equal(shelves[0], lineA.GetProperty("suggestedShelfId").GetGuid());
        Assert.Equal(4m, lineA.GetProperty("suggestedQuantity").GetDecimal());

        // A second card the place can't cover: nothing is issued.
        var refused = await SendAsync(admin, HttpMethod.Post, $"/api/v1/requisitions/{id}/issue", etag, new
        {
            date = InventoryApi.Today,
            lines = new[]
            {
                new { lineId = lineA.GetProperty("id").GetGuid(), warehouseId = warehouse, shelfId = (Guid?)shelves[0], quantity = 4m },
                new { lineId = lineB.GetProperty("id").GetGuid(), warehouseId = warehouse, shelfId = (Guid?)shelves[0], quantity = 5m },
            },
        });
        Assert.Equal("Stock.Insufficient", await refused.ProblemCodeAsync());
        Assert.Equal(10m, (await MaterialBodyAsync(admin, a)).GetProperty("stock").GetDecimal());

        var issued = await SendAsync(admin, HttpMethod.Post, $"/api/v1/requisitions/{id}/issue", etag, new
        {
            date = InventoryApi.Today,
            lines = new[]
            {
                new { lineId = lineA.GetProperty("id").GetGuid(), warehouseId = warehouse, shelfId = (Guid?)shelves[0], quantity = 4m },
                new { lineId = lineB.GetProperty("id").GetGuid(), warehouseId = warehouse, shelfId = (Guid?)shelves[1], quantity = 5m },
            },
        });
        var after = await issued.JsonAsync();
        var movements = await (await admin.GetAsync(U($"/api/v1/stock/movements?materialId={a}&type=issue"))).JsonAsync();
        var movement = Assert.Single(movements.GetProperty("items").EnumerateArray());

        Assert.Equal("delivered", after.GetProperty("status").GetString());
        Assert.Equal(after.GetProperty("number").GetString(), movement.GetProperty("documentNo").GetString());
        Assert.Equal(id, movement.GetProperty("requisitionId").GetGuid());
        Assert.Equal(6m, (await MaterialBodyAsync(admin, a)).GetProperty("stock").GetDecimal());
        Assert.Equal(0m, (await MaterialBodyAsync(admin, b)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S4_overdue_requisitions_are_filtered_Q8()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var card = await CardAsync(admin, "raw", warehouse, shelves[0], 10);
        var yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var (id, _, body) = await CreatedAsync(await RequisitionAsync(admin, dueDate: yesterday, warehouseId: warehouse, lines: (card, 1)));

        var overdue = await (await admin.GetAsync(U($"/api/v1/requisitions?status=overdue&warehouseId={warehouse}"))).JsonAsync();

        Assert.True(body.GetProperty("overdue").GetBoolean());
        Assert.Equal(id, Assert.Single(overdue.GetProperty("page").GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(1, overdue.GetProperty("counts").GetProperty("overdue").GetInt32());
    }

    [Fact]
    public async Task S5_completion_consumes_once_and_undoing_does_not_return_P3_P5()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var wire = await CardAsync(admin, "consumable", warehouse, shelves[0], 100);
        var (_, _, nodeId) = await MakeComponentAsync(admin); // project of 2 units, component quantity 1: lot size 2
        var (opId, etag, op) = await AddOpAsync(admin, nodeId);

        var planned = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag, PlanWith(op, consumables: [new { materialId = wire, quantity = 1.5m }]));
        var done = await CompleteAsync(admin, opId, planned.Headers.ETag!);
        var undone = await CompleteAsync(admin, opId, done.Headers.ETag!, completed: false);
        var again = await CompleteAsync(admin, opId, undone.Headers.ETag!);

        Assert.Equal(HttpStatusCode.OK, planned.StatusCode);
        Assert.True((await done.JsonAsync()).GetProperty("consumablesPosted").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(97m, (await MaterialBodyAsync(admin, wire)).GetProperty("stock").GetDecimal());
        var consumption = await (await admin.GetAsync(U($"/api/v1/stock/movements?materialId={wire}&type=consumption"))).JsonAsync();
        var movement = Assert.Single(consumption.GetProperty("items").EnumerateArray());
        Assert.Equal(-3m, movement.GetProperty("quantity").GetDecimal());
        Assert.Equal(opId, movement.GetProperty("operationId").GetGuid());
    }

    [Fact]
    public async Task S6_short_consumables_stop_the_completion_P4()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var gas = await CardAsync(admin, "consumable", warehouse, shelves[0], 1);
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (opId, etag, op) = await AddOpAsync(admin, nodeId);
        var planned = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag, PlanWith(op, consumables: [new { materialId = gas, quantity = 1m }]));

        var refused = await CompleteAsync(admin, opId, planned.Headers.ETag!);
        var now = await GetOperationAsync(admin, opId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("Stock.Insufficient", await refused.ProblemCodeAsync());
        Assert.False(now.GetProperty("completed").GetBoolean());
        Assert.Equal(1m, (await MaterialBodyAsync(admin, gas)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S7_inputs_take_raw_cards_and_consumables_take_consumable_cards_P1_P2()
    {
        using var admin = await factory.AdminClientAsync();
        var raw = await CardAsync(admin, "raw");
        var consumable = await CardAsync(admin, "consumable");
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (opId, etag, op) = await AddOpAsync(admin, nodeId);

        var wrongInput = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag,
            PlanWith(op, inputs: [new { kind = "material", refId = consumable, quantity = 2 }]));
        var wrongConsumable = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag,
            PlanWith(op, consumables: [new { materialId = raw, quantity = 1 }]));
        var right = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag,
            PlanWith(op, inputs: [new { kind = "material", refId = raw, quantity = 2 }], consumables: [new { materialId = consumable, quantity = 1 }]));

        Assert.Equal("Operation.InvalidInput", await wrongInput.ProblemCodeAsync());
        Assert.Equal("Operation.InvalidConsumable", await wrongConsumable.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, right.StatusCode);

        // P7: a card used by an operation is not deleted (it has no movements, so only the use stops it).
        var cardETag = await ETagOfAsync(admin, $"/api/v1/materials/{consumable}");
        var delete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/materials/{consumable}", cardETag);
        Assert.Equal("Material.InUse", await delete.ProblemCodeAsync());
    }

    [Fact]
    public async Task S8_component_materials_P6()
    {
        using var admin = await factory.AdminClientAsync();
        var raw = await CardAsync(admin, "raw");
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var etag = await ETagOfAsync(admin, $"/api/v1/nodes/{rootId}");

        var twice = await SendAsync(admin, HttpMethod.Put, $"/api/v1/nodes/{rootId}/materials", etag, new
        {
            materials = new[] { new { materialId = raw, quantity = 1m }, new { materialId = raw, quantity = 2m } },
        });
        var saved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/nodes/{rootId}/materials", etag, new
        {
            materials = new[] { new { materialId = raw, quantity = 2.4m } },
        });
        var node = await (await admin.GetAsync(U($"/api/v1/nodes/{rootId}"))).JsonAsync();

        Assert.Equal(HttpStatusCode.BadRequest, twice.StatusCode);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(2.4m, Assert.Single(node.GetProperty("materials").EnumerateArray()).GetProperty("quantity").GetDecimal());
    }

    [Fact]
    public async Task S9_reports_on_the_demo_warehouse_T1_T3_T4()
    {
        using var admin = await factory.AdminClientAsync();

        var stagnant = Codes(await (await admin.GetAsync(U("/api/v1/inventory/reports/stagnant?days=60"))).JsonAsync());
        var critical = Codes(await (await admin.GetAsync(U("/api/v1/inventory/reports/critical"))).JsonAsync());
        var expiring = await (await admin.GetAsync(U("/api/v1/inventory/reports/expiring?days=30"))).JsonAsync();
        var moving = await (await admin.GetAsync(U("/api/v1/inventory/reports/moving?days=60&limit=5"))).JsonAsync();

        Assert.Contains("SS304-2", stagnant);
        Assert.Contains("HOSE-12", stagnant);
        Assert.Contains("AL6061", critical);
        Assert.Contains("FLAP-125", critical);
        var gas = expiring.EnumerateArray().Single(l => l.GetProperty("item").GetProperty("code").GetString() == "GAS-MIX");
        Assert.True(gas.GetProperty("days").GetInt32() < 0);
        Assert.Contains(expiring.EnumerateArray(), l => l.GetProperty("item").GetProperty("code").GetString() == "PAINT-01");
        Assert.InRange(moving.GetArrayLength(), 1, 5);
    }

    [Fact]
    public async Task S10_the_dashboard_alerts_on_late_requisitions_and_low_stock_T5_T6()
    {
        using var admin = await factory.AdminClientAsync();

        var dashboard = await (await admin.GetAsync(U("/api/v1/inventory/dashboard"))).JsonAsync();
        var alerts = dashboard.GetProperty("alerts").EnumerateArray().ToList();
        var main = dashboard.GetProperty("warehouses").EnumerateArray().Single(w => w.GetProperty("code").GetString() == "WH-MAIN");
        var metals = dashboard.GetProperty("warehouses").EnumerateArray().Single(w => w.GetProperty("code").GetString() == "WH-MET");

        Assert.Contains(alerts, a => a.GetProperty("kind").GetString() == "requisition-overdue" && a.GetProperty("title").GetString()!.Contains("MR-2026-007", StringComparison.Ordinal));
        Assert.Contains(alerts, a => a.GetProperty("kind").GetString() == "stock-low");
        Assert.True(main.GetProperty("value").GetDecimal() > metals.GetProperty("value").GetDecimal()); // main includes its sub-warehouses
        Assert.True(dashboard.GetProperty("totals").GetProperty("openRequisitions").GetInt32() >= 3);
    }

    [Fact]
    public async Task S11_requisitions_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var card = await CardAsync(admin, "raw", warehouse, shelves[0], 1);
        var (id, etag, _) = await CreatedAsync(await RequisitionAsync(admin, lines: (card, 1)));
        await StatusAsync(admin, id, etag, "preparing");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.Set<AuditLogEntry>().CountAsync(e => e.EntityId == id && e.Entity == "inventory.requisitions"));
    }

    private static List<string> Codes(JsonElement rows) =>
        [.. rows.EnumerateArray().Select(r => r.GetProperty("item").GetProperty("code").GetString()!)];

    /// <summary>The operation's current plan with new inputs and consumables.</summary>
    private static object PlanWith(JsonElement op, object[]? inputs = null, object[]? consumables = null) => new
    {
        sequence = op.GetProperty("sequence").GetInt32(),
        name = op.GetProperty("name").GetString(),
        description = "",
        location = "internal",
        companyHourlyRate = 0,
        subcontractor = "",
        externalUnitCost = 0,
        earliestStart = op.GetProperty("earliestStart").GetString(),
        latestFinish = op.GetProperty("latestFinish").GetString(),
        plannedHours = 8,
        setupMinutes = 15,
        runMinutesPerUnit = 30,
        instructions = "",
        inputs = inputs ?? [],
        consumables = consumables ?? [],
    };
}
