using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateWarehouse;

/// <summary>W2: the new parent cannot be the warehouse itself or one of its sub-warehouses.</summary>
public sealed record UpdateWarehouseCommand(
    Guid Id, string Code, string Name, string Address, string Phones, Guid? ManagerId, Guid? ParentId, uint ExpectedVersion)
    : ICommand<WarehouseResponse>;
