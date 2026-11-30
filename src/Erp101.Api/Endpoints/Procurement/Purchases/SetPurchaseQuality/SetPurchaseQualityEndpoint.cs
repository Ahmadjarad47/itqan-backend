using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseQuality;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseQuality;

internal sealed class SetPurchaseQualityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("purchases/{id:guid}/quality", async (Guid id, SetPurchaseQualityRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetPurchaseQualityCommand(id, r.Result, r.CorrectiveAction, version), ct)).ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Record the quality check result (If-Match)")
            .WithDescription("result: passed | failed | null (clears it). A failed result needs a correctiveAction (400 Purchase.CorrectiveActionRequired); "
                + "any other result clears it. Only for a request without awards (422 Purchase.UseAward); with awards use awards/{awardId}/quality.");
}
