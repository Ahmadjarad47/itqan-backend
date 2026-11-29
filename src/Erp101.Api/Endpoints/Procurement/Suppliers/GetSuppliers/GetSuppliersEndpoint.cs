using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.GetSuppliers;

internal sealed class GetSuppliersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("suppliers", async (
                    ISender sender, CancellationToken ct, string? q = null, string? sort = null, Guid[]? ids = null,
                    int page = 1, int pageSize = 50) =>
                (await sender.Send(new GetSuppliersQuery(q, sort, ids, new PageRequest(page, pageSize)), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("Suppliers")
            .WithDescription("Paged, each with requestCount (the purchase requests that use it). q matches the name, category, contact person or city. sort: name | rating | city | category, '-' first to reverse. ids (repeated, up to 200) reads those suppliers.");
}
