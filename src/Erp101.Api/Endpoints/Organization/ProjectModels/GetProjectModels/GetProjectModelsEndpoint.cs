using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModels;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.GetProjectModels;

internal sealed class GetProjectModelsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{projectId:guid}/models", async (Guid projectId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectModelsQuery(projectId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Models)
            .WithSummary("موديلات المشروع مع وحداتها");
}
