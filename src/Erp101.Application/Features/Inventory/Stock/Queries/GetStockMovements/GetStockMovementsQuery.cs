using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

/// <summary>The movement log, newest first. Dates are the business date, both ends inclusive.</summary>
public sealed record GetStockMovementsQuery(
    Guid? MaterialId,
    Guid? WarehouseId,
    StockMovementType? Type,
    DateOnly? From,
    DateOnly? To,
    MovementDirection? Direction,
    ReceiptSource? Source,
    Guid? SupplierId,
    string? Search,
    PageRequest Page) : IQuery<PagedList<StockMovementListItem>>;
