using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrders;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.GetProductionOrders;

internal sealed class GetProductionOrdersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production-orders", async (
                    ISender sender, CancellationToken ct, Guid? projectId = null, string? status = null, string? q = null, int page = 1, int pageSize = 50) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<ProductionOrderStatus>(status, nameof(status), out var problem);
                return problem ?? (await sender.Send(new GetProductionOrdersQuery(projectId, parsed, q, new PageRequest(page, pageSize)), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("أوامر الإنتاج")
            .WithDescription("الأحدث أولاً. status: reserved | in-production | cancelled. q بيطابق الرقم أو مرجع العقد أو رمز المشروع. shortageCount = بطاقات ما انحجزت بالكامل.");
}
