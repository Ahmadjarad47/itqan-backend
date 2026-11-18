using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Requisitions.Commands.CreateRequisition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.CreateRequisition;

internal sealed class CreateRequisitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("requisitions", async (CreateRequisitionRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreateRequisitionCommand(
                    r.Origin, r.Number, r.DepartmentId, r.Requester ?? string.Empty, r.ProjectId, r.RequestDate, r.DueDate, r.WarehouseId,
                    r.Notes ?? string.Empty, r.Lines ?? []);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, x => x.Version, x => $"/api/v1/requisitions/{x.Id}");
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("إنشاء طلب احتياج")
            .WithDescription("origin: system (رقمه MR-<سنة>-NNN من الخادم) | paper (number لازم). departmentId أو requester لازم. "
                + "lines: [{ materialId, quantity, note? }]. بيبلّش بحالة new.");
}
