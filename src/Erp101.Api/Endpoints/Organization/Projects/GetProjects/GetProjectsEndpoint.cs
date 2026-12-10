using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Organization.Projects.Queries.GetProjects;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.GetProjects;

internal sealed class GetProjectsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects", async (
                    ISender sender,
                    CancellationToken ct,
                    string? q = null,
                    Guid? programId = null,
                    string? status = null,
                    string? kind = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<ProjectStatus>(status, nameof(status), out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                var parsedKind = KebabCaseEnum.ParseQuery<ProjectKind>(kind, nameof(kind), out var kindProblem); // spec 19: templates unless asked
                if (kindProblem is not null)
                {
                    return kindProblem;
                }

                return (await sender.Send(
                        new GetProjectsQuery(q, programId, parsed, parsedKind ?? ProjectKind.Template, new PageRequest(page, pageSize)), ct))
                    .ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("المشاريع مع البحث والترقيم")
            .WithDescription("q يبحث في الرمز والاسم والزبون. status: planning | active | on-hold | completed. "
                + "kind: template (الافتراضي، صفحة المشاريع) | production (قيد الإنتاج). كل مشروع فيه kind وsourceProjectId وsourceCode وcopyNumber.");
}
