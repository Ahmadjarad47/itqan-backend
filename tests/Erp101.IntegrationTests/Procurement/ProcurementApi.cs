using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Procurement;

/// <summary>Helpers over the part 06 endpoints. Names get a random suffix so tests never collide.</summary>
internal static class ProcurementApi
{
    public static string Day(int offset) => DateTime.UtcNow.AddDays(offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> SupplierAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/suppliers"), new
        {
            name = Unique("مورد"),
            category = "معادن وصاج",
            rating = 4,
            contactPerson = "جهة اتصال",
            phone = "+963 11 555 0000",
            email = "sales@supplier.example",
            city = "دمشق",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    /// <summary>A standalone request, or a supply request when <paramref name="materialId"/> is given.</summary>
    public static async Task<PurchaseFlow> PurchaseAsync(
        HttpClient client, decimal quantity = 10, Guid? materialId = null, Guid? warehouseId = null, string? title = null, string unit = "pcs")
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/purchases"), new
        {
            title = title ?? Unique("طلب شراء"),
            quantity,
            unit,
            priority = "normal",
            materialId,
            warehouseId,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return new PurchaseFlow(client, body.GetProperty("id").GetGuid(), response.Headers.ETag!);
    }

    /// <summary>The request a buy decision opened (component), read back by its id.</summary>
    public static async Task<PurchaseFlow> FlowOfAsync(HttpClient client, Guid purchaseId)
    {
        var response = await client.GetAsync(U($"/api/v1/purchases/{purchaseId}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return new PurchaseFlow(client, purchaseId, response.Headers.ETag!);
    }

    public static readonly string[] StageKeys =
    [
        "technical-info", "market-research", "rfq-sent", "options-presented", "mcdm-decision",
        "po-created", "lead-time", "delivered", "quality-control", "warehouse-receipt",
    ];

    /// <summary>
    /// Completes the stages in order up to and including <paramref name="until"/>, adding what each one needs (a contact, a quote
    /// chosen as the winner at <paramref name="price"/>, the ETA and warehouse, a passed quality check). Returns the last response.
    /// </summary>
    public static async Task<JsonElement> WalkAsync(PurchaseFlow flow, Guid supplier, Guid? warehouse, string until, decimal price = 8)
    {
        JsonElement last = default;
        var quoteId = Guid.Empty;
        foreach (var key in StageKeys)
        {
            switch (key)
            {
                case "rfq-sent":
                    await flow.OkAsync(HttpMethod.Post, "/contacts", new { supplierId = supplier, contactedAt = Day(-1), channel = "email", expectedReplyDate = Day(2) });
                    break;
                case "options-presented":
                    var withQuote = await flow.OkAsync(HttpMethod.Post, "/quotes", QuoteBody(supplier, price));
                    quoteId = withQuote.GetProperty("quotes").EnumerateArray().Last().GetProperty("id").GetGuid();
                    break;
                case "mcdm-decision":
                    await flow.OkAsync(HttpMethod.Post, $"/quotes/{quoteId}/choose");
                    break;
                case "lead-time":
                    var current = await flow.GetAsync();
                    await flow.OkAsync(HttpMethod.Put, string.Empty, new
                    {
                        title = current.GetProperty("title").GetString(),
                        quantity = current.GetProperty("quantity").GetDecimal(),
                        unit = current.GetProperty("unit").GetString(),
                        priority = "normal",
                        warehouseId = warehouse,
                        eta = Day(5),
                    });
                    break;
                case "quality-control":
                    await flow.OkAsync(HttpMethod.Put, "/quality", new { result = "passed" });
                    break;
            }

            last = await flow.OkAsync(
                HttpMethod.Put, $"/stages/{key}", new { done = true, startDate = key == "market-research" ? Day(-2) : null });
            if (key == until)
            {
                break;
            }
        }

        return last;
    }

    public static object QuoteBody(Guid supplier, decimal price = 8, decimal shipping = 20) => new
    {
        supplierId = supplier,
        unitPrice = price,
        leadTimeDays = 7,
        shippingCost = shipping,
        paymentTerms = "30 يوم",
        warranty = "سنة",
        validUntil = Day(30),
        receivedAt = Day(0),
        channel = "email",
        note = "",
    };
}
