using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;
using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Stock.Common;

/// <summary>The filter's query string, shared by the movement log, its grouped views and its totals.</summary>
internal sealed record StockMovementFilterParameters(
    Guid? MaterialId, Guid? WarehouseId, string? Type, DateOnly? From, DateOnly? To, string? Direction, string? Source, Guid? SupplierId, string? Q,
    string? DocumentNo, Guid? MovementId)
{
    public StockMovementFilter? ToFilter(out IResult? problem)
    {
        var type = KebabCaseEnum.ParseQuery<StockMovementType>(Type, "type", out problem);
        if (problem is not null)
        {
            return null;
        }

        var direction = KebabCaseEnum.ParseQuery<MovementDirection>(Direction, "direction", out problem);
        if (problem is not null)
        {
            return null;
        }

        var source = KebabCaseEnum.ParseQuery<ReceiptSource>(Source, "source", out problem);
        return problem is not null
            ? null
            : new StockMovementFilter(MaterialId, WarehouseId, type, From, To, direction, source, SupplierId, Q, DocumentNo, MovementId);
    }
}
