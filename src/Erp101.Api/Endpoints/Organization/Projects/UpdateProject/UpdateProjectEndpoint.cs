using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Commands.UpdateProject;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.UpdateProject;

internal sealed class UpdateProjectEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("projects/{id:guid}", async (Guid id, UpdateProjectRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(
                        new UpdateProjectCommand(id, r.Name, r.Customer, r.ProgramId, r.ProductionQuantity, r.DueDate, r.Status, version), ct))
                    .ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("تعديل مشروع (If-Match)")
            .WithDescription("الرمز ما بيتغيّر. programId = null بيطلّع المشروع من أي برنامج. الحالة حرّة.");
}
