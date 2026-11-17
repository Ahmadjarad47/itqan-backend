using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Tracking.Queries.GetProductionSchedule;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Tracking.GetProductionSchedule;

internal sealed class GetProductionScheduleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/schedule", async (
                    ISender sender, CancellationToken ct, Guid? projectId = null, DateOnly? from = null, DateOnly? to = null) =>
                (await sender.Send(new GetProductionScheduleQuery(projectId, from, to), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Tracking)
            .WithSummary("مخطط جانت")
            .WithDescription("العمليات اللي فترتها بتتقاطع مع [from, to] (yyyy-MM-dd، الاتنين اختياريين). "
                + "executor = اسم المحطة أو القسم أو المقاول. late = مش منجزة وفات آخر موعد.");
}
