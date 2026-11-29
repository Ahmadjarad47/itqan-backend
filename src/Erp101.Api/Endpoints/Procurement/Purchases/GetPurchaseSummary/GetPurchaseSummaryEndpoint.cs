using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseSummary;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.GetPurchaseSummary;

internal sealed class GetPurchaseSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("purchases/summary", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetPurchaseSummaryQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Figures over every purchase request")
            .WithDescription("all, open, awaitingQuotes, incoming, late, completed, withoutProject, committedValue.");
}
