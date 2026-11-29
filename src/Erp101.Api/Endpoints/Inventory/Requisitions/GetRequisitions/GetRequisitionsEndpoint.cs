using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionsFull;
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
                    string? view = null,
                    string? q = null,
                    string? sort = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var open = status == "open";
                var overdue = status == "overdue";
                RequisitionStatus? parsed = null;
                IResult? problem;
                if (!open && !overdue)
                {
                    parsed = KebabCaseEnum.ParseQuery<RequisitionStatus>(status, nameof(status), out problem);
                    if (problem is not null)
                    {
                        return problem;
                    }
                }

                var full = ListView.IsFull(view, out problem);
                if (problem is not null)
                {
                    return problem;
                }

                var parsedSort = KebabCaseEnum.ParseQuery<RequisitionSort>(sort, nameof(sort), out problem);
                if (problem is not null)
                {
                    return problem;
                }

                var query = new GetRequisitionsQuery(
                    parsed, open, overdue, warehouseId, projectId, q, parsedSort ?? RequisitionSort.Request, new PageRequest(page, pageSize));
                return full
                    ? (await sender.Send(new GetRequisitionsFullQuery(query), ct)).ToHttpResult()
                    : (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("طلبات الاحتياج")
            .WithDescription("مرقّمة، الأحدث أول. q: رقم الطلب أو مقدمه أو اسم القسم. sort: request | due | status | number. status: open (المفتوحة) | overdue (المتأخرة) | new | preparing | ready | delivered | cancelled. "
                + "counts بتعدّ المفتوحة وكل حالة والمتأخرة (حسب فلتر المستودع والمشروع). "
                + "view=full: كل عنصر بـ page.items هو نفس رد GET requisitions/{id} (البنود lines والنسخة version)، وcounts والترقيم كما هم.");
}
