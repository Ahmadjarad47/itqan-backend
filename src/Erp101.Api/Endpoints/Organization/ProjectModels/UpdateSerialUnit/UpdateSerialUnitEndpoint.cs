using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateSerialUnit;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.UpdateSerialUnit;

internal sealed class UpdateSerialUnitEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("models/{id:guid}/units/{unitId:guid}", async (
                    Guid id, Guid unitId, UpdateSerialUnitRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateSerialUnitCommand(id, unitId, r.Status, r.Note, version), ct))
                    .ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Models)
            .WithSummary("تعديل حالة وحدة وملاحظتها (If-Match تبع الموديل)")
            .WithDescription("status: planned | in-production | testing | delivered.");
}
