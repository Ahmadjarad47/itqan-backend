using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseContact;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.AddPurchaseContact;

internal sealed class AddPurchaseContactEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("purchases/{id:guid}/contacts", async (Guid id, AddPurchaseContactRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new AddPurchaseContactCommand(id, r.SupplierId, r.ContactedAt, r.Channel, r.ExpectedReplyDate, r.Note, version);
                return (await sender.Send(command, ct)).ToCreatedETagResult(http.Response, p => p.Version, p => $"/api/v1/purchases/{p.Id}");
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Record a supplier asked for a quotation (If-Match)")
            .WithDescription("channel: email | phone | whatsapp | visit | portal | other. Returns the whole request; the new contact is the last of contacts.");
}
