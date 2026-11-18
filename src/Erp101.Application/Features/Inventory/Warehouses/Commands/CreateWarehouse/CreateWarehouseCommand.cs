using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.CreateWarehouse;

/// <summary>A main warehouse, or a sub-warehouse when <paramref name="ParentId"/> is given.</summary>
public sealed record CreateWarehouseCommand(string Code, string Name, string Address, string Phones, Guid? ManagerId, Guid? ParentId)
    : ICommand<WarehouseResponse>;
