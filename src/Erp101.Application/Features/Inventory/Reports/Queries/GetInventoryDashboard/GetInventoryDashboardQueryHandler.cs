using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

internal sealed class GetInventoryDashboardQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetInventoryDashboardQuery, InventoryDashboardResponse>
{
    private const int RecentDays = 30;
    private const int ExpiryDays = 30;

    public async ValueTask<Result<InventoryDashboardResponse>> Handle(GetInventoryDashboardQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().ToListAsync(cancellationToken);
        var recent = await InventoryData.Movements(db, scope: null, today.AddDays(-RecentDays))
            .Select(m => new { m.WarehouseId, m.Quantity })
            .ToListAsync(cancellationToken);

        var summaries = warehouses
            .OrderBy(w => w.Code, CodeComparer.Instance)
            .Select(w =>
            {
                var scope = data.Scope(w.Id)!;
                var quantities = data.Materials.Select(m => (m, Quantity: InventoryData.QuantityIn(m, scope))).Where(x => x.Quantity > 0).ToList();
                var moves = recent.Where(m => scope.Contains(m.WarehouseId)).ToList();
                return new WarehouseSummary(
                    w.Id,
                    w.Code,
                    w.Name,
                    quantities.Count,
                    quantities.Sum(x => x.Quantity),
                    Math.Round(quantities.Sum(x => x.Quantity * x.m.UnitCost), 2),
                    moves.Count(m => m.Quantity > 0),
                    moves.Count(m => m.Quantity < 0),
                    moves.Where(m => m.Quantity > 0).Sum(m => m.Quantity),
                    -moves.Where(m => m.Quantity < 0).Sum(m => m.Quantity));
            })
            .ToList();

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
                AlertKind.RequisitionOverdue, AlertTone.Danger, $"طلب احتياج متأخر {r.Number}", $"موعد التسليم {r.DueDate:yyyy-MM-dd}", null, r.Id));
        }

        var totals = new DashboardTotals(
            data.Materials.Count,
            Math.Round(data.Materials.Sum(m => m.Stock * m.UnitCost), 2),
            critical.Count(c => c.Level == StockLevel.Empty),
            critical.Count(c => c.Level == StockLevel.Low),
            critical.Count(c => c.Level == StockLevel.Over),
            expiring.Count,
            open.Count,
            open.Count(r => r.DueDate < today));

        return new InventoryDashboardResponse(totals, summaries, alerts);
    }
}
