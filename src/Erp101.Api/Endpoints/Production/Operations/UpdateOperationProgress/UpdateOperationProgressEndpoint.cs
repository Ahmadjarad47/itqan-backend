using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.UpdateOperationProgress;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.UpdateOperationProgress;

internal sealed class UpdateOperationProgressEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("operations/{id:guid}/progress", async (
                    Guid id, UpdateOperationProgressRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateOperationProgressCommand(
                    id, r.ProgressMode, r.ProgressPercent, r.CompletedQuantity, r.ActualHours, r.OnTime, r.DelayReason ?? string.Empty, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("تحديث التقدّم (If-Match)")
            .WithDescription("progressMode: percent | quantity. progressPercent من 0 لـ 100. onTime = true بيمسح سبب التأخير.");
}
