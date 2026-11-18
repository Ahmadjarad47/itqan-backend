using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.DeleteWarehouse;

/// <summary>W3: its sub-warehouses move up to its parent; refused while it has stock or movements.</summary>
public sealed record DeleteWarehouseCommand(Guid Id, uint ExpectedVersion) : ICommand;
