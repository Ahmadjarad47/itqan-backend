using Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Materials.CreateMaterial;

/// <summary><see cref="Opening"/>: stock already on hand per place, each at its price. <see cref="Storage"/>: empty places.</summary>
public sealed record CreateMaterialRequest(
    string? Code,
    string Name,
    MaterialKind Kind,
    UnitOfMeasure Unit,
    decimal MinStock = 0,
    decimal MaxStock = 0,
    Guid? CategoryId = null,
    Guid? NatureId = null,
    CostMethod CostMethod = CostMethod.Average,
    MarginType MarginType = MarginType.Percent,
    decimal MarginValue = 0,
    string? Notes = null,
    decimal UnitCost = 0,
    IReadOnlyList<OpeningStock>? Opening = null,
    IReadOnlyList<StoragePlace>? Storage = null);
