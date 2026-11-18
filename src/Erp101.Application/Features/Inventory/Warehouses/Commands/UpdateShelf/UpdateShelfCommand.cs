using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateShelf;

/// <summary><paramref name="ExpectedVersion"/> is the warehouse's ETag (shelves are part of it).</summary>
public sealed record UpdateShelfCommand(Guid WarehouseId, Guid ShelfId, string Code, string Name, uint ExpectedVersion)
    : ICommand<WarehouseResponse>;
