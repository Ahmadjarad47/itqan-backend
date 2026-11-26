using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.GetSuppliers;

internal sealed class GetSuppliersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("suppliers", async (ISender sender, CancellationToken ct, string? q = null) =>
                (await sender.Send(new GetSuppliersQuery(q), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("Suppliers")
            .WithDescription("By name, each with requestCount (the purchase requests that use it). q matches the name, category, contact person or city.");
}
