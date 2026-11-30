using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 06 §6. Development only (<c>Seed:Demo</c>), after cards and trees exist: the suppliers and the purchase requests
/// at their stages. Completed demo requests post no receipt movement, so the 05a demo balances stay the front end's.
/// Each group is added only when empty.
/// </summary>
public static class ProcurementSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var nodes = await db.BomNodes.AsNoTracking().ToListAsync(cancellationToken);
        if (nodes.Count == 0)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var suppliers = await SuppliersAsync(db, cancellationToken);
        if (suppliers.Count == DemoProcurement.Suppliers.Length) // the demo requests quote all of them
        {
            await PurchasesAsync(db, nodes, suppliers, today, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Guid SupplierId(int index) => new($"01970000-0000-7000-800c-{index:x12}");

    private static async Task<Dictionary<string, Guid>> SuppliersAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Suppliers.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var index = 0;
            foreach (var s in DemoProcurement.Suppliers)
            {
                db.Suppliers.Add(Supplier.Create(s.Name, s.Category, s.Rating, s.Person, s.Phone, s.Email, s.City, SupplierId(++index)));
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        var byName = await db.Suppliers.ToDictionaryAsync(s => s.Name, s => s.Id, cancellationToken);
        // A demo supplier the user renamed or deleted is simply not there any more.
        return DemoProcurement.Suppliers.Where(s => byName.ContainsKey(s.Name)).ToDictionary(s => s.Key, s => byName[s.Name]);
    }

    private static async Task PurchasesAsync(
        ApplicationDbContext db, List<BomNode> nodes, Dictionary<string, Guid> suppliers, DateOnly today, CancellationToken cancellationToken)
    {
        if (await db.PurchaseRequests.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var cards = await db.Materials.AsNoTracking().ToDictionaryAsync(m => m.Code, m => m.Id, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Code, w => w.Id, cancellationToken);
        var quantities = await db.Projects.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.ProductionQuantity, cancellationToken);
        var byCode = nodes.Where(n => !n.IsRoot).ToDictionary(n => n.Code);
        var trees = nodes.GroupBy(n => n.ProjectId).ToDictionary(g => g.Key, g => new BomTree(g));
        var purchased = warehouses.GetValueOrDefault(DemoProcurement.PurchasedWarehouse);
        var year = today.Year;
        var index = 0;

        var numbers = new NumberSequence(db);
        string NextNumber() => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"PR-{year}-{++index:D3}");
        Guid NextId() => new($"01970000-0000-7000-800d-{index + 1:x12}");

        foreach (var (code, spec) in DemoProcurement.Components)
        {
            if (!byCode.TryGetValue(code, out var node))
            {
                continue;
            }

            var quantity = trees[node.ProjectId].QuantityPerEndProduct(node.Id) * quantities.GetValueOrDefault(node.ProjectId, 1);
            db.PurchaseRequests.Add(await BuildAsync(
                numbers, NextId(), NextNumber(), node.ProjectId, node.Id, null, purchased == Guid.Empty ? null : purchased, node.Name, quantity, node.Unit, spec, suppliers, today,
                cancellationToken));
        }

        db.PurchaseRequests.Add(await BuildAsync(
            numbers, NextId(), NextNumber(), null, null, null, null, DemoProcurement.StandaloneTitle, 20, UnitOfMeasure.Set, DemoProcurement.Standalone, suppliers, today,
            cancellationToken));

        foreach (var s in DemoProcurement.Supply)
        {
            if (!cards.TryGetValue(s.Card, out var card))
            {
                continue;
            }

            db.PurchaseRequests.Add(await BuildAsync(
                numbers, NextId(), NextNumber(), null, null, card, warehouses.GetValueOrDefault(s.Warehouse), s.Title, s.Quantity, s.Unit, s.Spec, suppliers, today,
                cancellationToken));
        }
    }

    /// <summary>Replays the request through its own rules, as a user would have, so the seed can't produce a state the API refuses.</summary>
    private static async Task<PurchaseRequest> BuildAsync(
        NumberSequence numbers, Guid id, string number, Guid? projectId, Guid? nodeId, Guid? materialId, Guid? warehouseId, string title, decimal quantity,
        UnitOfMeasure unit, DemoProcurement.Spec spec, Dictionary<string, Guid> suppliers, DateOnly today,
        CancellationToken cancellationToken)
    {
        var start = today.AddDays(-((spec.Done * 3) + 2));
        var eta = spec.Done >= 6 ? today.AddDays(spec.EtaOffset ?? 10) : (DateOnly?)null;
        var request = PurchaseRequest.Open(
            number, projectId, nodeId, materialId, new PurchaseData(title, quantity, unit, spec.Priority, warehouseId, eta, null), id);

        var quotes = spec.Quotes ?? [];
        var contactedAt = start.AddDays(6);
        if (spec.Done >= 2)
        {
            for (var i = 0; i < quotes.Length; i++)
            {
                var rfq = await numbers.NextAsync($"RFQ-{contactedAt.Year}", cancellationToken);
                request.AddContact(
                    string.Create(System.Globalization.CultureInfo.InvariantCulture, $"RFQ-{contactedAt.Year}-{rfq:D3}"),
                    suppliers[quotes[i].Supplier], contactedAt, DemoProcurement.Channels[i % 3], contactedAt.AddDays(3 + i),
                    i == 0 ? "أُرسلت المخططات الفنية مع طلب التسعير" : string.Empty);
            }
        }

        var quoteIds = new List<Guid>();
        if (spec.Done >= 3)
        {
            for (var i = 0; i < quotes.Length; i++)
            {
                var q = quotes[i];
                var quote = request.AddQuote(
                    suppliers[q.Supplier],
                    new QuoteData(
                        q.Price, q.LeadDays, i * 40, DemoProcurement.Terms[i % 3], i % 2 == 1 ? "6 أشهر" : "12 شهراً",
                        today.AddDays(20 + (i * 5)), contactedAt.AddDays(2 + i), DemoProcurement.Channels[i % 3], string.Empty)).Value;
                quoteIds.Add(quote.Id);
            }
        }

        if (spec.Done >= 4)
        {
            var scores = quoteIds
                .Select((quoteId, i) =>
                {
                    var (price, quality, delivery, reliability) = DemoProcurement.Scores[i % DemoProcurement.Scores.Length];
                    return (quoteId, Row: (IReadOnlyDictionary<string, int>)new Dictionary<string, int>
                    {
                        ["price"] = price, ["quality"] = quality, ["delivery"] = delivery, ["reliability"] = reliability,
                    });
                })
                .ToDictionary(x => x.quoteId, x => x.Row);
            request.SetMcdm(McdmMatrix.Default with { Scores = scores });
        }

        if (spec.Done >= 5)
        {
            request.SetAwards([new AwardLine(quoteIds[0], quantity)]);
        }

        var researchDays = 2 + (Math.Max(quotes.Length, 1) * 2);
        foreach (var key in Enum.GetValues<PurchaseStageKey>())
        {
            var index = (int)key;
            var date = start.AddDays(index * 3);
            DateOnly? startDate = key == PurchaseStageKey.MarketResearch && index <= spec.Done ? date.AddDays(-researchDays) : null;
            if (index < spec.Done && request.Awards.SingleOrDefault() is { } award)
            {
                // What each stage needs on the award, recorded just before it is completed.
                if (key == PurchaseStageKey.PoCreated)
                {
                    var po = await numbers.NextAsync($"PO-{date.Year}", cancellationToken);
                    request.SetOrder(award.Id, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"PO-{date.Year}-{po:D3}"), date, string.Empty);
                }
                else if (key == PurchaseStageKey.Delivered)
                {
                    request.SetArrival(award.Id, date, string.Empty);
                }
                else if (key == PurchaseStageKey.QualityControl)
                {
                    request.SetAwardQuality(
                        award.Id, spec.QualityFailed ? QualityResult.Failed : QualityResult.Passed, date, string.Empty,
                        spec.QualityFailed ? "إعادة الخزانة للمورد لوجود خدوش في الطلاء وطلب بديل" : string.Empty, today);
                }
                else if (key == PurchaseStageKey.WarehouseReceipt)
                {
                    request.Receive(award.Id, date); // the demo books no stock movement, so balances stay the front end's
                }
            }

            if (index < spec.Done)
            {
                request.SetStage(key, true, date, startDate, null, today);
            }
            else if (startDate is not null)
            {
                request.SetStage(key, false, null, startDate, null, today);
            }
        }

        return request;
    }
}
