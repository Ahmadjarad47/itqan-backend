using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchase;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.UpdatePurchase;

internal sealed class UpdatePurchaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("purchases/{id:guid}", async (Guid id, UpdatePurchaseRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdatePurchaseCommand(id, r.Title ?? string.Empty, r.Quantity, r.Unit, r.Priority, r.WarehouseId, r.Eta, r.RevisedEta, version, r.EtaRevisionReason);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Update a purchase request (If-Match)")
            .WithDescription("Title, quantity, unit, priority, destination warehouse and the ETAs. The warehouse is needed before the warehouse receipt (R4). "
                + "Once the request has awards the dates belong to them (422 Purchase.UseAward); changing revisedEta needs etaRevisionReason. "
                + "A received request is frozen (422 Purchase.Received).");
}
