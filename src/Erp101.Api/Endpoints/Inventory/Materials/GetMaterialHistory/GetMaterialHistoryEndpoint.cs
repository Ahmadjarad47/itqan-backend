using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialHistory;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetMaterialHistory;

internal sealed class GetMaterialHistoryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/{id:guid}/history", async (
                    Guid id,
                    ISender sender,
                    CancellationToken ct,
                    string? type = null,
                    bool incoming = false,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsedType = KebabCaseEnum.ParseQuery<StockMovementType>(type, nameof(type), out var problem);
                return problem
                    ?? (await sender.Send(new GetMaterialHistoryQuery(id, parsedType, incoming, new PageRequest(page, pageSize)), ct))
                        .ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Materials)
            .WithSummary("سجل الصنف مع الترقيم")
            .WithDescription("سطور دفتر الصنف من الأحدث. type: نوع الحركة. incoming=true: الكميات الداخلة بدون المناقلات.");
}
