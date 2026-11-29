using Erp101.Api.Endpoints.Procurement;
using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Supply.GetSupplyRequests;

internal sealed class GetSupplyRequestsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/supply-requests", async (
                    ISender sender,
                    CancellationToken ct,
                    string? segment = null,
                    string? q = null,
                    Guid? warehouseId = null,
                    Guid? materialId = null,
                    string? sort = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsedSegment = KebabCaseEnum.ParseQuery<SupplySegment>(segment, nameof(segment), out var segmentProblem);
                if (segmentProblem is not null)
                {
                    return segmentProblem;
                }

                var parsedSort = KebabCaseEnum.ParseQuery<SupplyRequestSort>(sort, nameof(sort), out var sortProblem);
                if (sortProblem is not null)
                {
                    return sortProblem;
                }

                var query = new GetSupplyRequestsQuery(
                    parsedSegment ?? SupplySegment.All, q, warehouseId, materialId, parsedSort ?? SupplyRequestSort.Number, new PageRequest(page, pageSize));
                return (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Supply)
            .WithSummary("Warehouse supply requests")
            .WithDescription("One page of the supply requests, with how many each tab holds and the value not yet received (counted over every "
                + "supply request). segment: all | open | awaiting | late | rejected | received | pending. sort: number | eta | priority | stage. "
                + "q matches the number, the title or the card's code or name. warehouseId includes sub-warehouses.");
}
