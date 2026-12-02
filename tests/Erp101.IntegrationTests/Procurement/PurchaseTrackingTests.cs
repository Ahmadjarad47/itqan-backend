using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;

namespace Erp101.IntegrationTests.Procurement;

/// <summary>The acceptance scenarios of docs/modules/11-procurement-tracking.md §8.</summary>
[Collection(ApiCollection.Name)]
public sealed class PurchaseTrackingTests(ApiFactory factory)
{
    [Fact]
    public async Task T1_a_component_request_is_filled_from_the_tree_and_there_is_only_one()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (made, _, madeTag) = await AddAsync(admin, rootId);
        var (bought, code, boughtTag) = await AddAsync(admin, rootId, quantity: 3);
        await DecideAsync(admin, made, madeTag, "make");
        var decided = await (await DecideAsync(admin, bought, boughtTag, "buy")).JsonAsync();
        var automatic = decided.GetProperty("purchaseId").GetGuid();
        await UploadedAsync(admin, "bom-node", bought, "spec.pdf");

        var listed = await (await admin.GetAsync(U($"/api/v1/purchases/purchasable-components?projectId={projectId}"))).JsonAsync();
        var component = Assert.Single(listed.EnumerateArray());
        Assert.Equal(code, component.GetProperty("code").GetString());
        Assert.Equal(automatic, component.GetProperty("requestId").GetGuid());
        Assert.Equal(1, component.GetProperty("specificationFiles").GetInt32());

        Assert.Equal("Purchase.ComponentNotBuy", await (await CreateForAsync(admin, made)).ProblemCodeAsync());
        var taken = await CreateForAsync(admin, bought);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Contains(automatic.ToString(), await taken.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Once the automatic request is gone, the buyer opens one by hand and the tree fills it.
        var existing = await FlowOfAsync(admin, automatic);
        Assert.True((await existing.SendAsync(HttpMethod.Delete, string.Empty)).IsSuccessStatusCode);
        var created = await CreateForAsync(admin, bought, note: "عاجل");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.JsonAsync();
        Assert.Equal(component.GetProperty("name").GetString(), body.GetProperty("title").GetString());
        Assert.Equal(component.GetProperty("lotSize").GetDecimal(), body.GetProperty("quantity").GetDecimal());
        Assert.Equal("عاجل", body.GetProperty("stages")[0].GetProperty("note").GetString());
        Assert.Equal(component.GetProperty("productName").GetString(), body.GetProperty("component").GetProperty("productName").GetString());
        Assert.Single(body.GetProperty("component").GetProperty("specificationFiles").EnumerateArray());
        Assert.NotEmpty(body.GetProperty("companyName").GetString()!);
    }

    [Fact]
    public async Task T3_contacts_get_rfq_numbers_and_keep_their_own_files()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin);
        var contact = new { supplierId = supplier, contactedAt = Day(-1), channel = "email" };
        await flow.OkAsync(HttpMethod.Post, "/contacts", contact);
        var two = await flow.OkAsync(HttpMethod.Post, "/contacts", contact);
        var first = two.GetProperty("contacts")[0];
        var second = two.GetProperty("contacts")[1];
        Assert.StartsWith("RFQ-", first.GetProperty("rfqNumber").GetString(), StringComparison.Ordinal);
        Assert.Equal(Sequence(first) + 1, Sequence(second));

        var firstId = first.GetProperty("id").GetGuid();
        var secondId = second.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Created, (await UploadForAsync(admin, flow.Id, "rfq-sent", firstId)).StatusCode);
        Assert.Equal("File.OwnerNotFound", await (await UploadForAsync(admin, flow.Id, "options-presented", firstId)).ProblemCodeAsync());
        Assert.Single((await FilesOfAsync(admin, flow.Id, firstId)).EnumerateArray());
        Assert.Empty((await FilesOfAsync(admin, flow.Id, secondId)).EnumerateArray());

        // A removed contact takes its files, and its number is not given again.
        await flow.GetAsync();
        await flow.OkAsync(HttpMethod.Delete, $"/contacts/{secondId}");
        await flow.OkAsync(HttpMethod.Delete, $"/contacts/{firstId}");
        Assert.Empty((await FilesOfAsync(admin, flow.Id, firstId)).EnumerateArray());
        var third = await flow.OkAsync(HttpMethod.Post, "/contacts", contact);
        Assert.True(Sequence(third.GetProperty("contacts")[0]) > Sequence(second));
    }

    [Fact]
    public async Task T4_every_stage_can_be_skipped_and_skipping_the_receipt_moves_no_stock()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 2));
        var flow = await PurchaseAsync(admin, materialId: card, warehouseId: warehouse, unit: "kg");

        Assert.Equal("Purchase.StageOrder", await (await SkipAsync(flow, "rfq-sent")).ProblemCodeAsync());
        foreach (var key in StageKeys)
        {
            Assert.Equal(HttpStatusCode.OK, (await SkipAsync(flow, key)).StatusCode);
        }

        var closed = await flow.GetAsync();
        Assert.True(closed.GetProperty("completed").GetBoolean());
        Assert.All(closed.GetProperty("stages").EnumerateArray(), s => Assert.True(s.GetProperty("skipped").GetBoolean()));
        Assert.Equal(10m, (await MaterialBodyAsync(admin, card)).GetProperty("stock").GetDecimal());
        Assert.Equal("Purchase.Received", await (await SkipAsync(flow, "technical-info")).ProblemCodeAsync());
    }

    [Fact]
    public async Task T6_two_suppliers_get_their_own_orders_dates_and_receipts()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "average", (warehouse, shelves[0], 10, 2));
        var (supplierA, _, _) = await SupplierAsync(admin);
        var (supplierB, _, _) = await SupplierAsync(admin);
        var flow = await PurchaseAsync(admin, quantity: 10, materialId: card, warehouseId: warehouse, unit: "kg");
        await flow.OkAsync(HttpMethod.Post, "/quotes", Offer(supplierA, 10, 6));
        var offered = await flow.OkAsync(HttpMethod.Post, "/quotes", Offer(supplierB, 20, 4));
        var a = offered.GetProperty("quotes")[0].GetProperty("id").GetGuid();
        var b = offered.GetProperty("quotes")[1].GetProperty("id").GetGuid();
        Assert.False(offered.GetProperty("quotes")[0].GetProperty("full").GetBoolean());

        var tooMuch = await flow.SendAsync(HttpMethod.Put, "/awards", new { awards = new[] { new { quoteId = a, quantity = 7 } } });
        Assert.Equal("Purchase.AwardQuantity", await tooMuch.ProblemCodeAsync());
        var partly = await flow.OkAsync(HttpMethod.Put, "/awards", new { awards = new[] { new { quoteId = a, quantity = 6 }, new { quoteId = b, quantity = 3 } } });
        Assert.Equal(1m, partly.GetProperty("uncoveredQuantity").GetDecimal());
        var awarded = await flow.OkAsync(HttpMethod.Put, "/awards", new { awards = new[] { new { quoteId = a, quantity = 6 }, new { quoteId = b, quantity = 4 } } });
        var first = $"/awards/{AwardOf(awarded, supplierA)}";
        var second = $"/awards/{AwardOf(awarded, supplierB)}";

        foreach (var key in StageKeys.Take(5))
        {
            await SkipAsync(flow, key);
        }

        var ordered = await flow.OkAsync(HttpMethod.Put, "/stages/po-created", new { done = true });
        var numbers = ordered.GetProperty("awards").EnumerateArray().Select(x => x.GetProperty("poNumber").GetString()).ToList();
        Assert.All(numbers, n => Assert.StartsWith("PO-", n, StringComparison.Ordinal));
        Assert.Equal(2, numbers.Distinct().Count());
        var locked = await flow.SendAsync(HttpMethod.Put, "/awards", new { awards = new[] { new { quoteId = a, quantity = 6 } } });
        Assert.Equal("Purchase.OrderIssued", await locked.ProblemCodeAsync());

        await flow.OkAsync(HttpMethod.Put, $"{first}/eta", new { eta = Day(5) });
        await flow.OkAsync(HttpMethod.Put, $"{second}/eta", new { eta = Day(-2) });
        var planned = await flow.OkAsync(HttpMethod.Put, "/stages/lead-time", new { done = true });
        Assert.True(planned.GetProperty("delayed").GetBoolean());
        var noReason = await flow.SendAsync(HttpMethod.Put, $"{second}/eta", new { eta = Day(-2), revisedEta = Day(3) });
        Assert.Equal("Purchase.EtaReasonRequired", await noReason.ProblemCodeAsync());
        var revised = await flow.OkAsync(HttpMethod.Put, $"{second}/eta", new { eta = Day(-2), revisedEta = Day(3), reason = "الجمارك" });
        Assert.False(revised.GetProperty("delayed").GetBoolean());
        Assert.Equal(5, revised.GetProperty("awards").EnumerateArray().Single(a => a.GetProperty("supplierId").GetGuid() == supplierB).GetProperty("etaDriftDays").GetInt32());
        Assert.Single(revised.GetProperty("etaRevisions").EnumerateArray());

        // Each supplier is transferred on its own; the request closes with the last one.
        await flow.OkAsync(HttpMethod.Put, $"{first}/arrival", new { date = Day(0) });
        await flow.OkAsync(HttpMethod.Put, $"{first}/quality", new { result = "passed" });
        var partial = await flow.OkAsync(HttpMethod.Post, $"{first}/receive", new { });
        Assert.False(partial.GetProperty("completed").GetBoolean());
        Assert.Equal(16m, (await MaterialBodyAsync(admin, card)).GetProperty("stock").GetDecimal());
        Assert.Equal("Purchase.Started", await (await flow.SendAsync(HttpMethod.Delete, string.Empty)).ProblemCodeAsync());

        await flow.OkAsync(HttpMethod.Put, $"{second}/arrival", new { date = Day(0) });
        await flow.OkAsync(HttpMethod.Put, $"{second}/quality", new { result = "passed" });
        var all = await flow.OkAsync(HttpMethod.Post, $"{second}/receive", new { });
        Assert.True(all.GetProperty("completed").GetBoolean());
        Assert.Equal(20m, (await MaterialBodyAsync(admin, card)).GetProperty("stock").GetDecimal());
        var movements = await (await admin.GetAsync(U($"/api/v1/stock/movements?materialId={card}&type=receipt"))).JsonAsync();
        var received = movements.GetProperty("items").EnumerateArray()
            .Where(m => m.GetProperty("source").GetString() == "supply")
            .Select(m => (m.GetProperty("supplierId").GetGuid(), m.GetProperty("quantity").GetDecimal(), m.GetProperty("unitCost").GetDecimal()))
            .ToHashSet();
        Assert.Equal([(supplierA, 6m, 10m), (supplierB, 4m, 20m)], received);

        // The supplier filter and counts see both suppliers, not only the larger one.
        var ofB = await (await admin.GetAsync(U($"/api/v1/purchases?supplierId={supplierB}"))).JsonAsync();
        Assert.Equal(flow.Id, Assert.Single(ofB.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        var summary = await admin.GetAsync(U("/api/v1/purchases/summary"));
        Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
    }

    /// <summary>The award of one supplier: the list is ordered by id, which says nothing about which quote came first.</summary>
    private static Guid AwardOf(JsonElement request, Guid supplier) =>
        request.GetProperty("awards").EnumerateArray().Single(a => a.GetProperty("supplierId").GetGuid() == supplier).GetProperty("id").GetGuid();

    private static object Offer(Guid supplier, decimal price, decimal offeredQuantity) =>
        new { supplierId = supplier, unitPrice = price, leadTimeDays = 7, shippingCost = 0, channel = "email", offeredQuantity };

    private static Task<HttpResponseMessage> SkipAsync(PurchaseFlow flow, string key) =>
        flow.SendAsync(HttpMethod.Put, $"/stages/{key}", new { done = true, skip = true });

    private static Task<HttpResponseMessage> CreateForAsync(HttpClient client, Guid nodeId, string? note = null) =>
        client.PostAsJsonAsync(U("/api/v1/purchases"), new { priority = "high", quantity = 0, unit = "pcs", nodeId, note });

    private static int Sequence(JsonElement contact) =>
        int.Parse(contact.GetProperty("rfqNumber").GetString()!.Split('-')[2], System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<HttpResponseMessage> UploadForAsync(HttpClient client, Guid purchase, string subKey, Guid subId)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Bytes(512));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "rfq.pdf");
        form.Add(new StringContent("purchase"), "ownerType");
        form.Add(new StringContent(purchase.ToString()), "ownerId");
        form.Add(new StringContent(subKey), "subKey");
        form.Add(new StringContent(subId.ToString()), "subId");
        return await client.PostAsync(U("/api/v1/files"), form);
    }

    private static async Task<JsonElement> FilesOfAsync(HttpClient client, Guid purchase, Guid subId) =>
        await (await client.GetAsync(U($"/api/v1/files?ownerType=purchase&ownerId={purchase}&subId={subId}"))).JsonAsync();
}
