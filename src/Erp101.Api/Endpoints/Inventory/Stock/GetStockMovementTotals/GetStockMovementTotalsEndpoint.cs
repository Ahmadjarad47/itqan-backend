using Erp101.Api.Endpoints.Inventory.Stock.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementTotals;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.GetStockMovementTotals;

internal sealed class GetStockMovementTotalsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("stock/movements/totals", async (ISender sender, [AsParameters] StockMovementFilterParameters parameters, CancellationToken ct) =>
            {
                if (parameters.ToFilter(out var problem) is not { } filter)
                {
                    return problem!;
                }

                return (await sender.Send(new GetStockMovementTotalsQuery(filter), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Stock)
            .WithSummary("مجاميع الدخول والخروج للحركات المطابقة")
            .WithDescription("بنفس فلاتر سجل الحركات، بدون المناقلات.");
}
