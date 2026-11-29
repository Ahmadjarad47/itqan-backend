using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialHistory;

/// <summary>The balances depend on every earlier movement, so the whole ledger is built and one page of it is sent.</summary>
internal sealed class GetMaterialHistoryQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetMaterialHistoryQuery, PagedList<LedgerRowResponse>>
{
    public async ValueTask<Result<PagedList<LedgerRowResponse>>> Handle(GetMaterialHistoryQuery query, CancellationToken cancellationToken)
    {
        var material = await db.Materials.AsNoTracking().SingleOrDefaultAsync(m => m.Id == query.Id, cancellationToken);
        if (material is null)
        {
            return MaterialErrors.NotFound;
        }

        var movements = await db.StockMovements.AsNoTracking().Where(m => m.MaterialId == query.Id).ToListAsync(cancellationToken);
        var ledger = StockLedger.Build(movements, material.CostMethod, material.UnitCost);
        var places = await PlaceNames.LoadAsync(db, cancellationToken);

        var matching = ledger.Rows
            .Where(r => query.Type is not { } type || r.Movement.Type == type)
            .Where(r => !query.Incoming || (r.Movement.Quantity > 0 && r.Movement.Type != StockMovementType.Transfer))
            .Reverse()
            .ToList();

        return new PagedList<LedgerRowResponse>(
            [.. matching.Skip(query.Page.Skip).Take(query.Page.Take).Select(r => r.ToResponse(places))],
            Math.Max(query.Page.Page, 1),
            query.Page.Take,
            matching.Count);
    }
}
