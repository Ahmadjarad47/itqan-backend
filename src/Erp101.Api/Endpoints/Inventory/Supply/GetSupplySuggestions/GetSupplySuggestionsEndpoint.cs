using Erp101.Api.Endpoints.Procurement;
using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Supply.GetSupplySuggestions;

internal sealed class GetSupplySuggestionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/supply-suggestions", async (
                    ISender sender, CancellationToken ct, string? q = null, bool? hasOpenRequest = null, int page = 1, int pageSize = 50) =>
                (await sender.Send(new GetSupplySuggestionsQuery(q, hasOpenRequest, new PageRequest(page, pageSize)), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(ProcurementTags.Supply)
            .WithSummary("Cards to refill")
            .WithDescription("Cards below their minimum, with the quantity to order (up to the maximum, or up to the minimum when there is no maximum) "
                + "and their open supply request, if any (openRequestId, openRequestNumber). Create the request with POST /purchases and a materialId. Paged by code; q matches code or name; hasOpenRequest keeps the cards with (or without) an open request.");
}
