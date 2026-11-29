using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Common;

/// <summary>A ledger row as the API sends it.</summary>
internal static class LedgerRows
{
    public static LedgerRowResponse ToResponse(this LedgerRow r, PlaceNames places) => new(
        r.Movement.Id,
        r.Movement.Type,
        r.Movement.Date,
        r.Movement.At,
        r.Movement.WarehouseId,
        places.WarehouseName(r.Movement.WarehouseId),
        r.Movement.ShelfId,
        places.ShelfCode(r.Movement.ShelfId),
        r.Movement.Quantity,
        Round(r.UnitPrice),
        Round(r.Amount),
        Round(r.IssuedCost),
        r.BalanceQuantity,
        Math.Round(r.AverageCost, 4),
        r.BalanceValue,
        r.Movement.Source,
        r.Movement.DocumentNo,
        r.Movement.Reference,
        r.Movement.TransferId);

    private static decimal? Round(decimal? value) => value is { } v ? Math.Round(v, 4) : null;
}
