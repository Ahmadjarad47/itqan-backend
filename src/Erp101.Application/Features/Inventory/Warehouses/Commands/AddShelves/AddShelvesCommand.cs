using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.AddShelves;

/// <summary>
/// One shelf (<paramref name="Code"/>, <paramref name="Name"/>) or a range (<paramref name="Prefix"/>, <paramref name="Count"/>:
/// PREFIX-01, -02… after the existing ones, W5). <paramref name="ExpectedVersion"/> is the warehouse's ETag.
/// </summary>
public sealed record AddShelvesCommand(Guid WarehouseId, string? Code, string? Name, string? Prefix, int? Count, uint ExpectedVersion)
    : ICommand<WarehouseResponse>;
