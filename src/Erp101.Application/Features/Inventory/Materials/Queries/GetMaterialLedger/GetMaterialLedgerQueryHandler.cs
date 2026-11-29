using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;

internal sealed class GetMaterialLedgerQueryHandler(IApplicationDbContext db) : IQueryHandler<GetMaterialLedgerQuery, MaterialLedgerResponse>
{
    private const int MaxRows = 1000;

    public async ValueTask<Result<MaterialLedgerResponse>> Handle(GetMaterialLedgerQuery query, CancellationToken cancellationToken)
    {
        var material = await db.Materials.AsNoTracking().SingleOrDefaultAsync(m => m.Id == query.Id, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        var movements = await db.StockMovements.AsNoTracking().Where(m => m.MaterialId == query.Id).ToListAsync(cancellationToken);
        var ledger = StockLedger.Build(movements, material.CostMethod, material.UnitCost);
        var places = await PlaceNames.LoadAsync(db, cancellationToken);

        return new MaterialLedgerResponse(
            material.Id,
            material.Code,
            material.Name,
            material.CostMethod,
            ledger.Quantity,
            Math.Round(ledger.Value, 2),
            Math.Round(ledger.UnitCost, 4),
            Math.Round(ledger.AverageCost, 4),
            [.. ledger.Rows.Skip(Math.Max(0, ledger.Rows.Count - MaxRows)).Select(r => r.ToResponse(places))],
            [.. ledger.Lots.Select(l => new LotResponse(l.Date, l.Quantity, Math.Round(l.UnitCost, 4), l.ExpiryDate, l.Reference))],
            ledger.Rows.Count > MaxRows);
    }
}
