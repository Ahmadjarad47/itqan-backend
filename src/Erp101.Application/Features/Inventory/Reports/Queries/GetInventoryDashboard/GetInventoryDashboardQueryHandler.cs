using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Common;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

internal sealed class GetInventoryDashboardQueryHandler(IApplicationDbContext db, TimeProvider time, IVersionedCache cache)
    : IQueryHandler<GetInventoryDashboardQuery, InventoryDashboardResponse>
{
    private const int RecentDays = 30;
    private const int ExpiryDays = 30;
    private const int AlertsPerKind = 25;
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The dashboard reads every card, so it is computed once per inventory change (and day) and shared: it does not depend on
    /// who asks, only on the permission the endpoint already checks.
    /// </summary>
    public async ValueTask<Result<InventoryDashboardResponse>> Handle(GetInventoryDashboardQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var dashboard = await cache.GetOrCreateAsync(
            CacheAreas.Inventory, $"dashboard:{today:yyyy-MM-dd}", CacheLifetime, token => ComputeAsync(today, token), cancellationToken);

        // A purchase can reach this state without touching the inventory, so the figure is counted outside the cache.
        var awaiting = await db.PurchaseRequests.AsNoTracking()
            .Where(p => p.MaterialId != null)
            .In(SupplySegment.Awaiting, today)
            .CountAsync(cancellationToken);

        return dashboard with { Totals = dashboard.Totals with { AwaitingReceipt = awaiting } };
    }

    /// <summary>The first alerts of each kind, in their order: a big store has one for every card under its limit.</summary>
    private static List<InventoryAlert> FirstOfEachKind(List<InventoryAlert> alerts)
    {
        var sent = new Dictionary<AlertKind, int>();
        return [.. alerts.Where(a => (sent[a.Kind] = sent.GetValueOrDefault(a.Kind) + 1) <= AlertsPerKind)];
    }

    /// <summary>
    /// Each warehouse stands for its whole subtree, so every balance and movement total is added to its warehouse and to each
    /// one above it. That is one pass over the data (times the depth of the tree), however many warehouses there are.
    /// </summary>
    private static List<WarehouseSummary> Summarize(
        IReadOnlyList<Warehouse> warehouses, InventoryData data, IReadOnlyList<MovementTotals> recent)
    {
        var chains = warehouses.ToDictionary(w => w.Id, w => data.Tree.SelfAndAncestors(w.Id));
        var onHand = warehouses.ToDictionary(w => w.Id, _ => (Items: 0, Quantity: 0m, Value: 0m));
        var moved = warehouses.ToDictionary(w => w.Id, w => new MovementTotals(w.Id, 0, 0, 0, 0));

        var held = new Dictionary<Guid, decimal>(); // one card's quantity per subtree, reused from card to card
        foreach (var material in data.Materials)
        {
            held.Clear();
            foreach (var location in material.Locations)
            {
                foreach (var id in chains.GetValueOrDefault(location.WarehouseId, []))
                {
                    held[id] = held.GetValueOrDefault(id) + location.Quantity;
                }
            }

            foreach (var (id, quantity) in held)
            {
                if (quantity > 0 && onHand.TryGetValue(id, out var total))
                {
                    onHand[id] = (total.Items + 1, total.Quantity + quantity, total.Value + (quantity * material.UnitCost));
                }
            }
        }

        foreach (var totals in recent)
        {
            foreach (var id in chains.GetValueOrDefault(totals.WarehouseId, []))
            {
                if (moved.TryGetValue(id, out var sum))
                {
                    moved[id] = sum.Plus(totals);
                }
            }
        }

        return [.. warehouses
            .OrderBy(w => w.Code, CodeComparer.Instance)
            .Select(w => new WarehouseSummary(
                w.Id, w.Code, w.Name, onHand[w.Id].Items, onHand[w.Id].Quantity, Math.Round(onHand[w.Id].Value, 2),
                moved[w.Id].InCount, moved[w.Id].OutCount, moved[w.Id].InQuantity, moved[w.Id].OutQuantity))];
    }

    private async Task<InventoryDashboardResponse> ComputeAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().ToListAsync(cancellationToken);
        var recent = await InventoryData.Movements(db, scope: null, today.AddDays(-RecentDays))
            .GroupBy(m => m.WarehouseId)
            .Select(g => new MovementTotals(
                g.Key,
                g.Count(m => m.Quantity > 0),
                g.Count(m => m.Quantity < 0),
                g.Sum(m => m.Quantity > 0 ? m.Quantity : 0),
                g.Sum(m => m.Quantity < 0 ? -m.Quantity : 0)))
            .ToListAsync(cancellationToken);

        var summaries = Summarize(warehouses, data, recent);

        var critical = StockReports.Critical(data, scope: null);
        var expiring = await StockReports.ExpiringAsync(db, data, scope: null, ExpiryDays, today, cancellationToken);
        var open = await db.Requisitions.AsNoTracking()
            .Where(r => r.Status != RequisitionStatus.Delivered && r.Status != RequisitionStatus.Cancelled)
            .Select(r => new { r.Id, r.Number, r.DueDate })
            .ToListAsync(cancellationToken);

        var alerts = new List<InventoryAlert>();
        foreach (var (material, _, level) in critical)
        {
            alerts.Add(level switch
            {
                StockLevel.Empty => new InventoryAlert(AlertKind.StockEmpty, AlertTone.Danger, "نفد المخزون", $"{material.Name} — {material.Stock:0.##} / {material.MinStock:0.##}", material.Id, null),
                StockLevel.Low => new InventoryAlert(AlertKind.StockLow, AlertTone.Warning, "تحت الحد الأدنى", $"{material.Name} — {material.Stock:0.##} / {material.MinStock:0.##}", material.Id, null),
                _ => new InventoryAlert(AlertKind.StockOver, AlertTone.Info, "فوق الحد الأقصى", $"{material.Name} — {material.Stock:0.##} / {material.MaxStock:0.##}", material.Id, null),
            });
        }

        foreach (var (material, lot, days) in expiring)
        {
            alerts.Add(days < 0
                ? new InventoryAlert(AlertKind.Expired, AlertTone.Danger, "منتهي الصلاحية", $"{material.Name} — {lot.Quantity:0.##}", material.Id, null)
                : new InventoryAlert(AlertKind.Expiring, AlertTone.Warning, $"تنتهي صلاحيته خلال {days} يوم", $"{material.Name} — {lot.Quantity:0.##}", material.Id, null));
        }

        foreach (var r in open.Where(r => r.DueDate < today).OrderBy(r => r.DueDate))
        {
            alerts.Add(new InventoryAlert(
                AlertKind.RequisitionOverdue, AlertTone.Danger, $"طلب احتياج متأخر {r.Number}", $"موعد التسليم {ArabicDates.Format(r.DueDate)}", null, r.Id));
        }

        var totals = new DashboardTotals(
            data.Materials.Count,
            Math.Round(data.Materials.Sum(m => m.Stock * m.UnitCost), 2),
            critical.Count(c => c.Level == StockLevel.Empty),
            critical.Count(c => c.Level == StockLevel.Low),
            critical.Count(c => c.Level == StockLevel.Over),
            expiring.Count,
            open.Count,
            open.Count(r => r.DueDate < today),
            data.Materials.Count(m => m.Stock > 0),
            AwaitingReceipt: 0); // counted on every request, see Handle
        var counts = new AlertCounts(
            alerts.Count(a => a.Tone == AlertTone.Danger),
            alerts.Count(a => a.Tone == AlertTone.Warning),
            alerts.Count(a => a.Tone == AlertTone.Info));

        return new InventoryDashboardResponse(totals, summaries, FirstOfEachKind(alerts), counts);
    }
}
