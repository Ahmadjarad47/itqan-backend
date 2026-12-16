using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Commands.CreateWorkstation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.CreateWorkstation;

internal sealed class CreateWorkstationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("workstations", async (CreateWorkstationRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateWorkstationCommand(r.Code, r.Name, r.HourlyRate, r.DepartmentId, r.LineId), ct))
                    .ToCreatedETagResult(response, w => w.Version, w => $"/api/v1/workstations/{w.Id}"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("إضافة محطة عمل")
            .WithDescription("الرمز اختياري (يتولّد WS-001 لو فاضي) وفريد، واسم المحطة فريد داخل الخط (409 Workstation.NameTaken). hourlyRate ≥ 0 هو أول سعر للمحطة، والأسعار بعدين بتنضاف بـ POST /workstations/{id}/rates. lineId اختياري.");
}
