using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

/// <summary>
/// One line. While the requisition is open, <see cref="Available"/> is the card's total stock and the suggested place
/// is the requested warehouse when it holds enough, else the fullest place (as the front end's issue form).
/// </summary>
public sealed record RequisitionLineResponse(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    UnitOfMeasure Unit,
    decimal Quantity,
    string Note,
    decimal Available,
    Guid? SuggestedWarehouseId,
    Guid? SuggestedShelfId,
    decimal SuggestedQuantity);
