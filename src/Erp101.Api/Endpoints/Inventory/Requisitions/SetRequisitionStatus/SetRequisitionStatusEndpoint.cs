using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Requisitions.Commands.SetRequisitionStatus;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.SetRequisitionStatus;

internal sealed class SetRequisitionStatusEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("requisitions/{id:guid}/status", async (Guid id, SetRequisitionStatusRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetRequisitionStatusCommand(id, r.Status, version), ct)).ToETagResult(http.Response, x => x.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Requisitions)
            .WithSummary("تغيير حالة طلب احتياج (If-Match)")
            .WithDescription("خطوة وحدة بين new ↔ preparing ↔ ready، أو cancelled من أي حالة مفتوحة. "
                + "delivered بس بالصرف (POST …/issue). الطلب المسلّم أو الملغى ما بيتغيّر.");
}
