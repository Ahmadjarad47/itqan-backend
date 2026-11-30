using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasableComponents;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.GetPurchasableComponents;

internal sealed class GetPurchasableComponentsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("purchases/purchasable-components", async (Guid projectId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetPurchasableComponentsQuery(projectId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("The components of a project that are bought")
            .WithDescription("Code, name, product (project) name, lot size, unit, number of specification files, and requestId when the component already has its request.");
}
