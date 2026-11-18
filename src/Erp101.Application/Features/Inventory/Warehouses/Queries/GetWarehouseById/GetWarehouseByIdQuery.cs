using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseById;

public sealed record GetWarehouseByIdQuery(Guid Id) : IQuery<WarehouseResponse>;
