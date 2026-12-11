using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;

namespace Erp101.IntegrationTests.Procurement;

/// <summary>Spec 06 §7: suppliers, purchase requests, the 10 stages, quotes, MCDM and the warehouse receipt (R1–R15).</summary>
[Collection(ApiCollection.Name)]
public sealed class ProcurementTests(ApiFactory factory)
{
    [Fact]
    public async Task S0_the_demo_suppliers_and_requests_are_seeded()
    {
        using var admin = await factory.AdminClientAsync();

        var suppliers = (await (await admin.GetAsync(U("/api/v1/suppliers?pageSize=200"))).JsonAsync()).GetProperty("items");
        var components = await (await admin.GetAsync(U("/api/v1/purchases?kind=component&pageSize=200"))).JsonAsync();
        var supply = await (await admin.GetAsync(U("/api/v1/purchases?kind=supply&pageSize=200"))).JsonAsync();
        var completed = await (await admin.GetAsync(U("/api/v1/purchases?state=completed&pageSize=200"))).JsonAsync();

        Assert.True(suppliers.GetArrayLength() >= 9);
        Assert.Contains(suppliers.EnumerateArray(), s => s.GetProperty("name").GetString() == "شركة دمشق للمعادن" && s.GetProperty("requestCount").GetInt32() > 0);
        Assert.True(components.GetProperty("total").GetInt32() >= 21);
        Assert.True(supply.GetProperty("total").GetInt32() >= 2);
        Assert.True(completed.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task S0b_no_stage_completes_while_a_required_field_is_empty_F6()
    {
        using var admin = await factory.AdminClientAsync();
        // Created as a buy decision does it: without custom values (the demo makes «مركز التكلفة» required).
        var created = await admin.PostAsJsonAsync(U("/api/v1/purchases"), new { title = Unique("طلب شراء"), quantity = 1, unit = "pcs", priority = "normal" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.JsonAsync()).GetProperty("id").GetGuid();

        var refused = await SendAsync(admin, HttpMethod.Put, $"/api/v1/purchases/{id}/stages/technical-info", created.Headers.ETag, new { done = true });
        var skipped = await SendAsync(admin, HttpMethod.Put, $"/api/v1/purchases/{id}/stages/technical-info", created.Headers.ETag, new { done = true, skip = true });
        Assert.Equal("CustomField.Required", await refused.ProblemCodeAsync());
        Assert.Contains("مركز التكلفة", await refused.Content.ReadAsStringAsync());
        Assert.Equal("CustomField.Required", await skipped.ProblemCodeAsync());

        var etag = await FillRequiredAsync(admin, id, created.Headers.ETag!);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/purchases/{id}/stages/technical-info", etag, new { done = true })).StatusCode);
    }

    [Fact]
    public async Task S1_viewers_read_and_each_permission_writes_its_own_part()
    {
        using var admin = await factory.AdminClientAsync();
        var (viewRole, _) = await CreateRoleAsync(admin, Permissions.ProcurementView);
        var (supplierRole, _) = await CreateRoleAsync(admin, Permissions.ProcurementView, Permissions.SuppliersManage);
        var (manageRole, _) = await CreateRoleAsync(admin, Permissions.ProcurementView, Permissions.ProcurementManage);
        var (stockRole, _) = await CreateRoleAsync(admin, Permissions.InventoryView, Permissions.InventoryManage);
        using var viewer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, viewRole)).Email, "First12345");
        using var suppliers = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, supplierRole)).Email, "First12345");
        using var buyer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, manageRole)).Email, "First12345");
        using var keeper = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, stockRole)).Email, "First12345");
        var (supplier, supplierETag, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin);

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/purchases"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/purchases/{flow.Id}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/suppliers"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(U("/api/v1/purchases"), new { title = "x", quantity = 1, unit = "pcs", priority = "normal" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(viewer, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/technical-info", flow.ETag, new { done = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = Unique("مورد"), rating = 3 })).StatusCode);

        // suppliers.manage edits suppliers only; procurement.manage edits requests only.
        Assert.Equal(HttpStatusCode.Created, (await suppliers.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = Unique("مورد"), rating = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(suppliers, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/technical-info", flow.ETag, new { done = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(buyer, HttpMethod.Delete, $"/api/v1/suppliers/{supplier}", supplierETag)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(buyer, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/technical-info", flow.ETag, new { done = true })).StatusCode);

        // Warehouse staff open supply requests (inventory.manage) but cannot work the stages.
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var supplyRequest = await keeper.PostAsJsonAsync(U("/api/v1/purchases"), new { title = "توريد", quantity = 5, unit = "kg", priority = "high", materialId = card, warehouseId = warehouse });
        Assert.Equal(HttpStatusCode.Created, supplyRequest.StatusCode);
        Assert.Equal("supply", (await supplyRequest.JsonAsync()).GetProperty("kind").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(keeper, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/technical-info", flow.ETag, new { done = true })).StatusCode);
    }

    [Fact]
    public async Task S2_a_buy_decision_opens_the_component_request_and_make_drops_it_R1_R2()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, rootId, quantity: 3);

        var bought = await DecideAsync(admin, node, etag, "buy", 12);
        var purchaseId = (await bought.JsonAsync()).GetProperty("purchaseId").GetGuid();
        var request = await (await admin.GetAsync(U($"/api/v1/purchases/{purchaseId}"))).JsonAsync();

        Assert.Equal(HttpStatusCode.OK, bought.StatusCode);
        Assert.Matches(@"^PR-\d{4}-\d{3}$", request.GetProperty("number").GetString());
        Assert.Equal("component", request.GetProperty("kind").GetString());
        Assert.Equal(node, request.GetProperty("nodeId").GetGuid());
        Assert.Equal(projectId, request.GetProperty("projectId").GetGuid());
        Assert.Equal("مكوّن اختبار", request.GetProperty("title").GetString());
        Assert.Equal(6m, request.GetProperty("quantity").GetDecimal()); // production quantity 2 × 3 per end product
        Assert.Equal("technical-info", request.GetProperty("currentStage").GetString());

        // Deciding buy again keeps the same request.
        var again = await DecideAsync(admin, node, bought.Headers.ETag!, "buy", 12);
        Assert.Equal(purchaseId, (await again.JsonAsync()).GetProperty("purchaseId").GetGuid());

        // make with no stage done removes it.
        var made = await DecideAsync(admin, node, again.Headers.ETag!, "make");
        Assert.Equal(JsonValueKind.Null, (await made.JsonAsync()).GetProperty("purchaseId").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/purchases/{purchaseId}"))).StatusCode);

        // Buy again, start it, then make keeps it.
        var rebought = await DecideAsync(admin, node, made.Headers.ETag!, "buy");
        var second = (await rebought.JsonAsync()).GetProperty("purchaseId").GetGuid();
        Assert.NotEqual(purchaseId, second);
        var flow = await FlowOfAsync(admin, second);
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("technical-info")).StatusCode);

        var undecided = await DecideAsync(admin, node, rebought.Headers.ETag!, null);
        Assert.Equal(second, (await undecided.JsonAsync()).GetProperty("purchaseId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/purchases/{second}"))).StatusCode);
    }

    [Fact]
    public async Task S3_stages_advance_in_order_and_reopen_only_from_the_end_R3()
    {
        using var admin = await factory.AdminClientAsync();
        var flow = await PurchaseAsync(admin);

        Assert.Equal("Purchase.StageOrder", await (await flow.StageAsync("market-research", startDate: Day(-1))).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("technical-info")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("market-research", startDate: Day(-1))).StatusCode);

        Assert.Equal("Purchase.StageOrder", await (await flow.StageAsync("technical-info", done: false)).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("market-research", done: false)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("technical-info", done: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/nonsense", flow.ETag, new { done = true })).StatusCode);
    }

    [Fact]
    public async Task S4_each_stage_says_what_is_missing_R4_R5()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin);

        await flow.StageAsync("technical-info", date: Day(-3));
        var done = (await (await admin.GetAsync(U($"/api/v1/purchases/{flow.Id}"))).JsonAsync()).GetProperty("stages")[0];
        Assert.Equal(Day(-3), done.GetProperty("date").GetString());

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("market-research")).ProblemCodeAsync()); // no start date
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("market-research", startDate: Day(-2))).StatusCode);

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("rfq-sent")).ProblemCodeAsync()); // no contact
        await flow.OkAsync(HttpMethod.Post, "/contacts", new { supplierId = supplier, contactedAt = Day(-1), channel = "phone" });
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("rfq-sent")).StatusCode);

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("options-presented")).ProblemCodeAsync()); // no quote
        await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplier));
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("options-presented")).StatusCode);

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("mcdm-decision")).ProblemCodeAsync()); // no chosen quote
        var quote = (await flow.GetAsync()).GetProperty("quotes")[0].GetProperty("id").GetGuid();
        var award = await AwardAsync(flow, quote);
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("mcdm-decision")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("po-created")).StatusCode);

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("lead-time")).ProblemCodeAsync()); // no ETA
        await flow.OkAsync(HttpMethod.Put, $"/awards/{award}/eta", new { eta = Day(4) });
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("lead-time")).StatusCode);
        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("delivered")).ProblemCodeAsync()); // nothing arrived
        await flow.OkAsync(HttpMethod.Put, $"/awards/{award}/arrival", new { date = Day(0) });

        Assert.Equal("Purchase.StageBlocked", await (await flow.StageAsync("quality-control")).ProblemCodeAsync()); // no result
    }

    [Fact]
    public async Task S5_a_quote_marks_the_reply_and_choosing_it_sets_supplier_and_price_R6_R7()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplierA, _, _) = await SupplierAsync(admin);
        var (supplierB, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin, quantity: 10);

        var withContact = await flow.OkAsync(HttpMethod.Post, "/contacts", new { supplierId = supplierA, contactedAt = Day(-5), channel = "email", expectedReplyDate = Day(-1) });
        Assert.True(withContact.GetProperty("contacts")[0].GetProperty("overdue").GetBoolean());
        Assert.Equal(1, withContact.GetProperty("overdueContacts").GetInt32());

        var quoteA = (await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplierA, 40, 20))).GetProperty("quotes")[0];
        var afterB = await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplierB, 55, 0));
        var contact = afterB.GetProperty("contacts")[0];
        Assert.True(contact.GetProperty("replied").GetBoolean());
        Assert.False(contact.GetProperty("overdue").GetBoolean());
        Assert.Equal(0, afterB.GetProperty("overdueContacts").GetInt32());
        Assert.Equal(420m, quoteA.GetProperty("total").GetDecimal()); // 40 × 10 + 20
        var quoteAId = quoteA.GetProperty("id").GetGuid();
        var quoteBId = afterB.GetProperty("quotes")[1].GetProperty("id").GetGuid();

        var awardId = await AwardAsync(flow, quoteAId);
        var chosen = await flow.GetAsync();
        Assert.Equal(supplierA, chosen.GetProperty("supplierId").GetGuid());
        Assert.Equal(40m, chosen.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(awardId, chosen.GetProperty("awards")[0].GetProperty("id").GetGuid());
        Assert.Equal(10m, chosen.GetProperty("quotes")[0].GetProperty("awardedQuantity").GetDecimal());

        var editedChosen = await flow.OkAsync(HttpMethod.Put, $"/quotes/{quoteAId}", QuoteBody(supplierA, 45, 20));
        Assert.Equal(45m, editedChosen.GetProperty("unitPrice").GetDecimal());
        var editedOther = await flow.OkAsync(HttpMethod.Put, $"/quotes/{quoteBId}", QuoteBody(supplierB, 10, 0));
        Assert.Equal(45m, editedOther.GetProperty("unitPrice").GetDecimal());

        Assert.Equal("Purchase.StageBlocked", await (await flow.SendAsync(HttpMethod.Delete, $"/quotes/{quoteAId}")).ProblemCodeAsync()); // awarded
        var unawarded = await flow.OkAsync(HttpMethod.Put, "/awards", new { awards = Array.Empty<object>() });
        Assert.Equal(JsonValueKind.Null, unawarded.GetProperty("supplierId").ValueKind);
        Assert.Equal(JsonValueKind.Null, unawarded.GetProperty("unitPrice").ValueKind);
        var removed = await flow.OkAsync(HttpMethod.Delete, $"/quotes/{quoteAId}");
        Assert.Single(removed.GetProperty("quotes").EnumerateArray());
        Assert.Equal(
            "Purchase.QuoteNotFound",
            await (await flow.SendAsync(HttpMethod.Put, "/awards", new { awards = new[] { new { quoteId = quoteAId, quantity = 1 } } })).ProblemCodeAsync());
    }

    [Fact]
    public async Task S6_mcdm_scores_and_ranks_follow_the_weighted_sum_R8()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplierA, _, _) = await SupplierAsync(admin);
        var (supplierB, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin);
        await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplierA, 40));
        var withBoth = await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplierB, 55));
        var a = withBoth.GetProperty("quotes")[0].GetProperty("id").GetGuid();
        var b = withBoth.GetProperty("quotes")[1].GetProperty("id").GetGuid();
        var criteria = new object[]
        {
            new { id = "price", name = "السعر", weight = 35 },
            new { id = "quality", name = "الجودة", weight = 30 },
            new { id = "delivery", name = "مدة التوريد", weight = 20 },
            new { id = "reliability", name = "الموثوقية", weight = 15 },
        };

        var set = await flow.OkAsync(HttpMethod.Put, "/mcdm", new
        {
            criteria,
            scores = new Dictionary<Guid, object>
            {
                [a] = new { price = 10, quality = 5, delivery = 5, reliability = 10 },
                [b] = new { price = 5, quality = 10, delivery = 10, reliability = 10 },
            },
        });

        var results = set.GetProperty("mcdm").GetProperty("results").EnumerateArray().ToDictionary(r => r.GetProperty("quoteId").GetGuid());
        Assert.Equal(75m, results[a].GetProperty("score").GetDecimal());
        Assert.Equal(82.5m, results[b].GetProperty("score").GetDecimal());
        Assert.Equal(2, results[a].GetProperty("rank").GetInt32());
        Assert.Equal(1, results[b].GetProperty("rank").GetInt32());

        var tooHigh = await flow.SendAsync(HttpMethod.Put, "/mcdm", new { criteria, scores = new Dictionary<Guid, object> { [a] = new { price = 11 } } });
        var zeroWeight = await flow.SendAsync(HttpMethod.Put, "/mcdm", new { criteria = new[] { new { id = "price", name = "السعر", weight = 0 } }, scores = new Dictionary<Guid, object>() });
        var unknownQuote = await flow.SendAsync(HttpMethod.Put, "/mcdm", new { criteria, scores = new Dictionary<Guid, object> { [Guid.NewGuid()] = new { price = 5 } } });
        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);
        Assert.Equal("Purchase.McdmInvalid", await tooHigh.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, zeroWeight.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknownQuote.StatusCode);
    }

    [Fact]
    public async Task S7_a_supply_request_walks_the_flow_and_refills_its_card_R9_R10()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 2));
        var (supplier, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin, quantity: 5, materialId: card, warehouseId: warehouse, unit: "kg");

        var before = await flow.GetAsync();
        Assert.Equal("supply", before.GetProperty("kind").GetString());
        var final = await WalkAsync(flow, supplier, warehouse, "warehouse-receipt", price: 8);

        Assert.True(final.GetProperty("completed").GetBoolean());
        Assert.Equal("مكتمل ومستلم", final.GetProperty("status").GetString());
        Assert.Equal(100m, final.GetProperty("progress").GetDecimal());
        var material = await MaterialBodyAsync(admin, card);
        Assert.Equal(15m, material.GetProperty("stock").GetDecimal());
        var movements = await (await admin.GetAsync(U($"/api/v1/stock/movements?materialId={card}&type=receipt"))).JsonAsync();
        var receipt = movements.GetProperty("items").EnumerateArray().Single(m => m.GetProperty("source").GetString() == "supply");
        Assert.Equal(5m, receipt.GetProperty("quantity").GetDecimal());
        Assert.Equal(8m, receipt.GetProperty("unitCost").GetDecimal());
        Assert.Equal(final.GetProperty("number").GetString(), receipt.GetProperty("documentNo").GetString());
        Assert.Equal(supplier, receipt.GetProperty("supplierId").GetGuid());
        Assert.Equal(flow.Id, receipt.GetProperty("purchaseId").GetGuid());

        // R10: the receipt cannot be reopened and the request is frozen.
        Assert.Equal("Purchase.Received", await (await flow.StageAsync("warehouse-receipt", done: false)).ProblemCodeAsync());
        Assert.Equal("Purchase.Received", await (await flow.SendAsync(HttpMethod.Put, string.Empty, new { title = "x", quantity = 1, unit = "kg", priority = "normal" })).ProblemCodeAsync());
        Assert.Equal(15m, (await MaterialBodyAsync(admin, card)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S8_a_component_request_opens_its_purchased_card_and_sets_the_purchase_price_R4_R9()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (node, code, etag) = await AddAsync(admin, rootId, quantity: 2);
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (supplier, _, _) = await SupplierAsync(admin);
        var decided = await DecideAsync(admin, node, etag, "buy");
        var flow = await FlowOfAsync(admin, (await decided.JsonAsync()).GetProperty("purchaseId").GetGuid());

        // No destination warehouse yet: everything else passes, the transfer does not.
        var checkedBody = await WalkAsync(flow, supplier, warehouse: null, "quality-control", price: 12.5m);
        var receive = $"/awards/{checkedBody.GetProperty("awards")[0].GetProperty("id").GetGuid()}/receive";
        var blocked = await flow.SendAsync(HttpMethod.Post, receive, new { });
        Assert.Equal("Purchase.StageBlocked", await blocked.ProblemCodeAsync());

        var current = await flow.GetAsync();
        await flow.OkAsync(HttpMethod.Put, string.Empty, new
        {
            title = current.GetProperty("title").GetString(),
            quantity = current.GetProperty("quantity").GetDecimal(),
            unit = "pcs",
            priority = "normal",
            warehouseId = warehouse,
        });
        var received = await flow.OkAsync(HttpMethod.Post, receive, new { });

        Assert.True(received.GetProperty("completed").GetBoolean());
        var quantity = received.GetProperty("quantity").GetDecimal(); // 2 (production) × 2 (per end product)
        Assert.Equal(4m, quantity);
        var cards = await (await admin.GetAsync(U($"/api/v1/materials?q={code}"))).JsonAsync();
        var purchased = Assert.Single(cards.GetProperty("items").EnumerateArray());
        Assert.Equal("purchased", purchased.GetProperty("kind").GetString());
        var body = await MaterialBodyAsync(admin, purchased.GetProperty("id").GetGuid());
        Assert.Equal(quantity, body.GetProperty("stock").GetDecimal());
        Assert.Equal(12.5m, body.GetProperty("unitCost").GetDecimal());
        var componentNode = await (await admin.GetAsync(U($"/api/v1/nodes/{node}"))).JsonAsync();
        Assert.Equal(12.5m, componentNode.GetProperty("purchaseUnitPrice").GetDecimal());
    }

    [Fact]
    public async Task S9_a_failed_quality_check_needs_its_action_and_blocks_the_receipt_R4_R14()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (supplier, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin);
        var delivered = await WalkAsync(flow, supplier, warehouse, "delivered");
        var award = $"/awards/{delivered.GetProperty("awards")[0].GetProperty("id").GetGuid()}";

        var noAction = await flow.SendAsync(HttpMethod.Put, $"{award}/quality", new { result = "failed" });
        Assert.Equal(HttpStatusCode.BadRequest, noAction.StatusCode);
        Assert.Equal("Purchase.CorrectiveActionRequired", await noAction.ProblemCodeAsync());
        var failed = await flow.OkAsync(HttpMethod.Put, $"{award}/quality", new { result = "failed", correctiveAction = "إرجاع للمورد" });
        Assert.Equal("إرجاع للمورد", failed.GetProperty("correctiveAction").GetString());
        Assert.Equal("Purchase.UseAward", await (await flow.SendAsync(HttpMethod.Put, "/quality", new { result = "passed" })).ProblemCodeAsync());
        await flow.OkAsync(HttpMethod.Put, "/stages/quality-control", new { done = true });

        Assert.Equal("Purchase.StageBlocked", await (await flow.SendAsync(HttpMethod.Post, $"{award}/receive", new { })).ProblemCodeAsync());
        Assert.Equal("مرفوض بالجودة", (await flow.GetAsync()).GetProperty("status").GetString());

        var passed = await flow.OkAsync(HttpMethod.Put, $"{award}/quality", new { result = "passed", correctiveAction = "يُتجاهل" });
        Assert.Equal(string.Empty, passed.GetProperty("correctiveAction").GetString());
        Assert.Equal(HttpStatusCode.OK, (await flow.SendAsync(HttpMethod.Post, $"{award}/receive", new { })).StatusCode);
    }

    [Fact]
    public async Task S10_supply_suggestions_list_low_cards_with_their_open_request_R15()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var code = Unique("LOW").ToUpperInvariant();
        var created = await admin.PostAsJsonAsync(U("/api/v1/materials"), new
        {
            code,
            name = "بطاقة ناقصة",
            kind = "raw",
            unit = "kg",
            minStock = 10,
            maxStock = 50,
            costMethod = "fifo",
            opening = new[] { new { warehouseId = warehouse, shelfId = shelves[0], quantity = 3m, unitCost = 1m } },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var card = (await created.JsonAsync()).GetProperty("id").GetGuid();

        var suggestion = (await (await admin.GetAsync(U($"/api/v1/inventory/supply-suggestions?q={code}"))).JsonAsync())
            .GetProperty("items").EnumerateArray().Single(s => s.GetProperty("item").GetProperty("materialId").GetGuid() == card);
        Assert.Equal(47m, suggestion.GetProperty("suggestedQuantity").GetDecimal());
        Assert.Equal(JsonValueKind.Null, suggestion.GetProperty("openRequestId").ValueKind);

        var flow = await PurchaseAsync(admin, quantity: 47, materialId: card, warehouseId: warehouse, unit: "kg");
        var withRequest = (await (await admin.GetAsync(U($"/api/v1/inventory/supply-suggestions?q={code}"))).JsonAsync())
            .GetProperty("items").EnumerateArray().Single(s => s.GetProperty("item").GetProperty("materialId").GetGuid() == card);
        Assert.Equal(flow.Id, withRequest.GetProperty("openRequestId").GetGuid());
    }

    [Fact]
    public async Task S11_deleting_follows_the_started_rules_R11_R12_R13()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, supplierETag, _) = await SupplierAsync(admin);
        var (spare, spareETag, _) = await SupplierAsync(admin);

        // R11
        var started = await PurchaseAsync(admin);
        await started.StageAsync("technical-info");
        var unstarted = await PurchaseAsync(admin);
        var conflict = await started.SendAsync(HttpMethod.Delete, string.Empty);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("Purchase.Started", await conflict.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await unstarted.SendAsync(HttpMethod.Delete, string.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/purchases/{unstarted.Id}"))).StatusCode);

        // R13
        await started.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplier));
        var inUse = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/suppliers/{supplier}", supplierETag);
        Assert.Equal("Supplier.InUse", await inUse.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/suppliers/{spare}", spareETag)).StatusCode);

        // R12: deleting components removes their unstarted requests and unlinks the started ones.
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (idle, _, idleETag) = await AddAsync(admin, rootId);
        var (busy, _, busyETag) = await AddAsync(admin, rootId);
        var idleRequest = (await (await DecideAsync(admin, idle, idleETag, "buy")).JsonAsync()).GetProperty("purchaseId").GetGuid();
        var busyRequest = (await (await DecideAsync(admin, busy, busyETag, "buy")).JsonAsync()).GetProperty("purchaseId").GetGuid();
        await (await FlowOfAsync(admin, busyRequest)).StageAsync("technical-info");

        var idleETagNow = await ETagOfAsync(admin, $"/api/v1/nodes/{idle}");
        var busyETagNow = await ETagOfAsync(admin, $"/api/v1/nodes/{busy}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{idle}", idleETagNow)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{busy}", busyETagNow)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/purchases/{idleRequest}"))).StatusCode);
        var kept = await (await admin.GetAsync(U($"/api/v1/purchases/{busyRequest}"))).JsonAsync();
        Assert.Equal(JsonValueKind.Null, kept.GetProperty("nodeId").ValueKind);
        Assert.Equal(JsonValueKind.Null, kept.GetProperty("projectId").ValueKind);
        Assert.Equal("standalone", kept.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task S12_the_list_filters_by_kind_stage_and_state()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var title = Unique("فلتر");
        var open = await PurchaseAsync(admin, title: title);
        var incoming = await PurchaseAsync(admin, title: title);
        await WalkAsync(incoming, supplier, null, "po-created");

        async Task<int> CountAsync(string filter) =>
            (await (await admin.GetAsync(U($"/api/v1/purchases?q={Uri.EscapeDataString(title)}&{filter}"))).JsonAsync()).GetProperty("total").GetInt32();

        Assert.Equal(2, await CountAsync("kind=standalone"));
        Assert.Equal(0, await CountAsync("kind=component"));
        Assert.Equal(1, await CountAsync("stage=technical-info"));
        Assert.Equal(1, await CountAsync("stage=lead-time"));
        Assert.Equal(1, await CountAsync("state=incoming"));
        Assert.Equal(0, await CountAsync("state=completed"));
        Assert.Equal(2, await CountAsync("state=open"));
        Assert.Equal(1, await CountAsync($"supplierId={supplier}"));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/purchases?state=nonsense"))).StatusCode);

        var item = (await (await admin.GetAsync(U($"/api/v1/purchases?q={Uri.EscapeDataString(title)}&state=incoming"))).JsonAsync()).GetProperty("items")[0];
        Assert.Equal("lead-time", item.GetProperty("currentStage").GetString());
        Assert.Equal(6, item.GetProperty("doneStages").GetInt32());
        Assert.Equal(incoming.Id, item.GetProperty("id").GetGuid());
        Assert.NotEqual(open.Id, item.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task S13_stale_versions_are_refused_and_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var flow = await PurchaseAsync(admin);
        var stale = flow.ETag;
        Assert.Equal(HttpStatusCode.OK, (await flow.StageAsync("technical-info")).StatusCode);

        var refused = await flow.SendAsync(HttpMethod.Put, "/stages/technical-info", stale, new { done = false });
        Assert.Equal(HttpStatusCode.PreconditionFailed, refused.StatusCode);
        var missing = await SendAsync(admin, HttpMethod.Put, $"/api/v1/purchases/{flow.Id}/stages/technical-info", null, new { done = false });
        Assert.Equal(HttpStatusCode.PreconditionRequired, missing.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == flow.Id && e.Entity == "procurement.purchase_requests" && e.Action == AuditAction.Insert));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == flow.Id && e.Entity == "procurement.purchase_requests" && e.Action == AuditAction.Update));
    }

    [Fact]
    public async Task S14_suppliers_are_unique_by_name_and_rated_one_to_five()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, etag, body) = await SupplierAsync(admin);
        var name = body.GetProperty("name").GetString();

        var duplicate = await admin.PostAsJsonAsync(U("/api/v1/suppliers"), new { name, rating = 3 });
        var badRating = await admin.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = Unique("مورد"), rating = 6 });
        var badEmail = await admin.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = Unique("مورد"), rating = 3, email = "not-an-email" });
        var updated = await SendAsync(admin, HttpMethod.Put, $"/api/v1/suppliers/{id}", etag, new { name, category = "كهرباء", rating = 5, city = "حلب" });

        Assert.Equal("Supplier.NameTaken", await duplicate.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, badRating.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badEmail.StatusCode);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(5, (await updated.JsonAsync()).GetProperty("rating").GetInt32());
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/suppliers/{id}", etag, new { name, rating = 4 })).StatusCode);
        var found = await (await admin.GetAsync(U($"/api/v1/suppliers?q={Uri.EscapeDataString(name!)}"))).JsonAsync();
        Assert.Single(found.GetProperty("items").EnumerateArray());
    }
}
