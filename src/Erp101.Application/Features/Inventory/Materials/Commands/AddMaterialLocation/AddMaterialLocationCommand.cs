using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;

namespace Erp101.Application.Features.Inventory.Materials.Commands.AddMaterialLocation;

/// <summary>Designates an empty storage place for the card (nothing happens if it is already there).</summary>
public sealed record AddMaterialLocationCommand(Guid Id, Guid WarehouseId, Guid? ShelfId, uint ExpectedVersion) : ICommand<MaterialResponse>;
