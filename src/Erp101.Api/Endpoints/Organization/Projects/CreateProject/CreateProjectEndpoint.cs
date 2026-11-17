using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Commands.CreateProject;
using Erp101.Domain.Bom;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.CreateProject;

internal sealed class CreateProjectEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects", async (CreateProjectRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(
                        new CreateProjectCommand(
                            r.Code,
                            r.Name,
                            r.Customer,
                            r.ProgramId,
                            r.ProductionQuantity,
                            r.DueDate,
                            r.Discipline ?? Discipline.Mechanical,
                            r.Description ?? string.Empty),
                        ct))
                    .ToCreatedETagResult(response, p => p.Version, p => $"/api/v1/projects/{p.Id}"))
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("إنشاء مشروع")
            .WithDescription("بيبلّش بحالة planning، ومعه جذر شجرة المنتج (المستوى 0) برمز المشروع واسمه. programId اختياري. "
                + "dueDate بصيغة yyyy-MM-dd. discipline (افتراضي mechanical) وdescription للجذر. الرد فيه rootNodeId.");
}
