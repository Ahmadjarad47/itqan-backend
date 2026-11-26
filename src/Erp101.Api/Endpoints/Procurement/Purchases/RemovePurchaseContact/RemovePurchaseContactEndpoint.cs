using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.RemovePurchaseContact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.RemovePurchaseContact;

internal sealed class RemovePurchaseContactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete(
                "purchases/{id:guid}/contacts/{contactId:guid}",
                async (Guid id, Guid contactId, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    return (await sender.Send(new RemovePurchaseContactCommand(id, contactId, version), ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Remove a contact (If-Match)")
            .WithDescription("Returns the whole request. Refused for the last contact while the rfq-sent stage is done (422 Purchase.StageBlocked).");
}
