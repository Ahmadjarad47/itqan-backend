using Erp101.Api.Endpoints.Inventory.Stock.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementGroups;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.GetStockMovementGroups;

internal sealed class GetStockMovementGroupsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("stock/movements/groups", async (
                    ISender sender, [AsParameters] StockMovementFilterParameters parameters, CancellationToken ct,
                    string? by = null, int page = 1, int pageSize = 50) =>
            {
                if (parameters.ToFilter(out var problem) is not { } filter)
                {
                    return problem!;
                }

                var grouping = KebabCaseEnum.ParseQuery<MovementGrouping>(by ?? "item", nameof(by), out problem);
                return grouping is not { } known
                    ? problem!
                    : (await sender.Send(new GetStockMovementGroupsQuery(filter, known, new PageRequest(page, pageSize)), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Stock)
            .WithSummary("الحركات مجمّعة")
            .WithDescription("by: item | day | type | document، بنفس فلاتر سجل الحركات. كل مجموعة محسوبة على كل حركاتها المطابقة.");
}
