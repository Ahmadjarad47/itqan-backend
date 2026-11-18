using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;

/// <summary>
/// A product card, optionally with opening stock per place and empty storage places (M4). Without a code the server
/// suggests one (M1). <paramref name="UnitCost"/> is the card's cost until its first receipt.
/// </summary>
public sealed record CreateMaterialCommand(
    string? Code,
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
    decimal UnitCost,
    IReadOnlyList<OpeningStock> Opening,
    IReadOnlyList<StoragePlace> Storage) : ICommand<MaterialResponse>;
