using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.RemoveShelf;

/// <summary>W4: refused while the shelf has stock or movements. <paramref name="ExpectedVersion"/> is the warehouse's ETag.</summary>
public sealed record RemoveShelfCommand(Guid WarehouseId, Guid ShelfId, uint ExpectedVersion) : ICommand<WarehouseResponse>;
