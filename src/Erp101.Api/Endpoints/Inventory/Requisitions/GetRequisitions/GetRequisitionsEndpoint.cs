using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.GetRequisitions;

internal sealed class GetRequisitionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("requisitions", async (
                    ISender sender,
                    CancellationToken ct,
                    string? status = null,
                    Guid? warehouseId = null,
                    Guid? projectId = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var open = status == "open";
                var overdue = status == "overdue";
                var parsed = open || overdue ? null : KebabCaseEnum.ParseQuery<RequisitionStatus>(status, nameof(status), out var problem);
                if (!open && !overdue && status is not null && parsed is null)
                {
                    return KebabCaseEnum.ParseQuery<RequisitionStatus>(status, nameof(status), out var invalid) is null ? invalid! : Results.BadRequest();
                }

                var query = new GetRequisitionsQuery(parsed, open, overdue, warehouseId, projectId, new PageRequest(page, pageSize));
                return (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("طلبات الاحتياج")
            .WithDescription("الأحدث أول، مرقّمة. status: open (المفتوحة) | overdue (المتأخرة) | new | preparing | ready | delivered | cancelled. "
                + "counts بتعدّ المفتوحة وكل حالة والمتأخرة (حسب فلتر المستودع والمشروع).");
}
