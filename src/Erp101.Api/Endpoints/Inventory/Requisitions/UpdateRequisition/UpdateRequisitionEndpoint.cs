using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Requisitions.Commands.UpdateRequisition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.UpdateRequisition;

internal sealed class UpdateRequisitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("requisitions/{id:guid}", async (Guid id, UpdateRequisitionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateRequisitionCommand(
                    id, r.DepartmentId, r.Requester ?? string.Empty, r.ProjectId, r.RequestDate, r.DueDate, r.WarehouseId, r.Notes ?? string.Empty,
                    r.Lines ?? [], version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, x => x.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("تعديل طلب احتياج (If-Match)")
            .WithDescription("بس وهو new أو preparing (422 Requisition.NotEditable). الأسطر بتنبدّل كلها، والرقم ما بيتغيّر.");
}
