using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.DeletePurchase;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.DeletePurchase;

internal sealed class DeletePurchaseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("purchases/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeletePurchaseCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Delete a purchase request (If-Match)")
            .WithDescription("Only while no stage is done (409 Purchase.Started).");
}
