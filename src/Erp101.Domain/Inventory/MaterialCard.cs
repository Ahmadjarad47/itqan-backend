using Erp101.Domain.Bom;

namespace Erp101.Domain.Inventory;

/// <summary>The editable data of a product card (everything but its stock and cost).</summary>
public sealed record MaterialCard(
    string Code,
    string Name,
    MaterialKind Kind,
    UnitOfMeasure Unit,
    decimal MinStock,
    decimal MaxStock,
    Guid? CategoryId,
    Guid? NatureId,
    CostMethod CostMethod,
    MarginType MarginType,
    decimal MarginValue,
    string Notes);
