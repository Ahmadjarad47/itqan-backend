using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Commands.UpdateMaterial;

/// <summary>The card's data. A new cost method re-reads the unit cost from the whole history (S8).</summary>
public sealed record UpdateMaterialCommand(
    Guid Id,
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
    string Notes,
    uint ExpectedVersion) : ICommand<MaterialResponse>;
