using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.SetOperationCompletion;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.SetOperationCompletion;

internal sealed class SetOperationCompletionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("operations/{id:guid}/completion", async (
                    Guid id, SetOperationCompletionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetOperationCompletionCommand(id, r.Completed, r.ActualFinish, version), ct))
                    .ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("إنجاز العملية أو إلغاء إنجازها (If-Match)")
            .WithDescription("الإنجاز: التقدّم 100%، وactualFinish = المبعوت أو الموجود أو اليوم، وonTime = actualFinish ≤ latestFinish. "
                + "إلغاء الإنجاز بيمسح actualFinish.");
}
