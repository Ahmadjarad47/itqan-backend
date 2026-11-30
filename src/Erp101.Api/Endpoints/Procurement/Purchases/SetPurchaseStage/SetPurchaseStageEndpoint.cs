using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseStage;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseStage;

internal sealed class SetPurchaseStageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("purchases/{id:guid}/stages/{key}", async (Guid id, string key, SetPurchaseStageRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                if (KebabCaseEnum.ParseQuery<PurchaseStageKey>(key, nameof(key), out var keyProblem) is not { } stageKey)
                {
                    return keyProblem ?? Results.BadRequest();
                }

                var command = new SetPurchaseStageCommand(id, stageKey, r.Done, r.Date, r.StartDate, r.Note, version, r.Skip);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Complete or reopen a stage (If-Match)")
            .WithDescription("key: technical-info | market-research | rfq-sent | options-presented | mcdm-decision | po-created | lead-time | delivered | "
                + "quality-control | warehouse-receipt. Stages advance in order and reopen only from the end (422 Purchase.StageOrder). "
                + "Each stage has a precondition (422 Purchase.StageBlocked says what is missing). Completing without a date uses today; "
                + "a null date, startDate or note keeps the stored value. skip=true completes any stage without its precondition. Completing po-created numbers the missing orders. "
                + "delivered, quality-control and warehouse-receipt also complete by themselves when every award finished that step. Skipping warehouse-receipt closes "
                + "the request without moving stock; a done warehouse-receipt cannot be reopened (422 Purchase.Received).");
}
