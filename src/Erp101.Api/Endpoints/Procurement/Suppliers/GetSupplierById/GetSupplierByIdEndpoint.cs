using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Suppliers.Queries.GetSupplierById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.GetSupplierById;

internal sealed class GetSupplierByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("suppliers/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetSupplierByIdQuery(id), ct)).ToETagResult(response, s => s.Version))
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("One supplier (returns an ETag)");
}
