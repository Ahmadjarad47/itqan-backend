using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;
using Erp101.Domain.People;
using Erp101.Domain.Production;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Tracking.GetProductionPool;

internal sealed class GetProductionPoolEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/pool", async (
                    ISender sender, CancellationToken ct, Guid? projectId = null, string? state = null, int page = 1, int pageSize = 50) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<PoolState>(state, nameof(state), out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                return (await sender.Send(new GetProductionPoolQuery(projectId, parsed, new PageRequest(page, pageSize)), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Tracking)
            .WithSummary("حوض التصنيع")
            .WithDescription("مكوّنات make مع حالة مسارها، مرتّبة بالرمز ومقسّمة صفحات، مع totals لكل المكوّنات. state: unplanned | running | late | done. "
                + "counts بتعدّ كل الحالات حسب فلتر المشروع (مش حسب فلتر الحالة).");
}
