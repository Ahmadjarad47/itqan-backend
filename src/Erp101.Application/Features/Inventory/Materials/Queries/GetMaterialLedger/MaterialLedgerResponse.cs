using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;

/// <summary>Rows are oldest first, as the ledger runs. <c>Truncated</c>: only the newest rows are included.</summary>
public sealed record MaterialLedgerResponse(
    Guid MaterialId,
    string Code,
    string Name,
    CostMethod CostMethod,
    decimal Quantity,
    decimal Value,
    decimal UnitCost,
    decimal AverageCost,
    IReadOnlyList<LedgerRowResponse> Rows,
    IReadOnlyList<LotResponse> Lots,
    bool Truncated = false);
