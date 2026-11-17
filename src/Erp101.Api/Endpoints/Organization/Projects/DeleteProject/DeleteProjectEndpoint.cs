using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Commands.DeleteProject;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.DeleteProject;

internal sealed class DeleteProjectEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("projects/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteProjectCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("حذف مشروع (If-Match)، بس وهو قيد التخطيط، مع موديلاته ووحداته");
}
