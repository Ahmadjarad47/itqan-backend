using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.IssueRequisition;

internal sealed class IssueRequisitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("requisitions/{id:guid}/issue", async (Guid id, IssueRequisitionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new IssueRequisitionCommand(id, r.Date, r.Lines ?? [], version), ct)).ToETagResult(http.Response, x => x.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("صرف طلب احتياج (If-Match)")
            .WithDescription("lines: [{ lineId, warehouseId, shelfId?, quantity (0 لحد المطلوب), sellPrice? }]. كل الأسطر بتنصرف سوا أو ولا وحدة "
                + "(422 Stock.Insufficient مع اسم المادة). الحركات رقم مستندها رقم الطلب، والطلب بيصير delivered.");
}
