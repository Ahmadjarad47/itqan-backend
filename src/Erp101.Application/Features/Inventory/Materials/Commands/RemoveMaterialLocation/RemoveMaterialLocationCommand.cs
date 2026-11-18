using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;

namespace Erp101.Application.Features.Inventory.Materials.Commands.RemoveMaterialLocation;

/// <summary>Removes a storage place of the card, only when its quantity is 0.</summary>
public sealed record RemoveMaterialLocationCommand(Guid Id, Guid WarehouseId, Guid? ShelfId, uint ExpectedVersion) : ICommand<MaterialResponse>;
