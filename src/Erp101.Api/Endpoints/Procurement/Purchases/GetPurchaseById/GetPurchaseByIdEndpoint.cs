using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.GetPurchaseById;

internal sealed class GetPurchaseByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("purchases/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetPurchaseByIdQuery(id), ct)).ToETagResult(response, p => p.Version))
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("One purchase request (returns an ETag)")
            .WithDescription("With its 10 stages, contacts, quotes (total = price × quantity + shipping), the MCDM matrix with each quote's score and rank, "
                + "and the computed values: current stage, progress, status, research days, ETA delay, overdue contacts. The ETag covers all of it.");
}
