using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Commands.UpdateWorkstation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.UpdateWorkstation;

internal sealed class UpdateWorkstationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("workstations/{id:guid}", async (Guid id, UpdateWorkstationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateWorkstationCommand(id, r.Code, r.Name, r.DepartmentId, r.LineId, version), ct))
                    .ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("تعديل محطة عمل (If-Match)")
            .WithDescription("الرمز لو فاضي بيبقى زي ما هو. اسم المحطة فريد داخل الخط: 409 Workstation.NameTaken، والرمز: 409 Workstation.CodeTaken.");
}
