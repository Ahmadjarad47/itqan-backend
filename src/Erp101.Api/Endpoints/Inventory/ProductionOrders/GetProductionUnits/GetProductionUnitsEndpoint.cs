using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionUnits;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.GetProductionUnits;

internal sealed class GetProductionUnitsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/units", async (
                    ISender sender, CancellationToken ct, string? state = null, Guid? projectId = null, int page = 1, int pageSize = 50) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<SerialUnitStatus>(state, nameof(state), out var problem);
                return problem ?? (await sender.Send(new GetProductionUnitsQuery(parsed, projectId, new PageRequest(page, pageSize)), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("المنتجات قيد الإنتاج: الوحدات التسلسلية")
            .WithDescription("الرقم التسلسلي، المشروع، الموديل (التهيئة)، الحالة، وأمر الإنتاج. state: planned | in-production | testing | delivered.");
}
