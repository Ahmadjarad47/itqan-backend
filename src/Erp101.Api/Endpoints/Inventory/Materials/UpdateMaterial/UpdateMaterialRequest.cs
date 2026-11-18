using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Materials.UpdateMaterial;

public sealed record UpdateMaterialRequest(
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
    string? Notes);
