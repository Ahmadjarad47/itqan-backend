using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseContact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.UpdatePurchaseContact;

internal sealed class UpdatePurchaseContactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/contacts/{contactId:guid}",
                async (Guid id, Guid contactId, UpdatePurchaseContactRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new UpdatePurchaseContactCommand(id, contactId, r.ContactedAt, r.Channel, r.ExpectedReplyDate, r.Note, r.Replied, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Update a contact (If-Match)")
            .WithDescription("The contact's supplier never changes. replied is set automatically when that supplier's quote is added, and can be set by hand.");
}
