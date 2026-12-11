using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Queries.GetProjectById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.GetProjectById;

internal sealed class GetProjectByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetProjectByIdQuery(id), ct)).ToETagResult(response, p => p.Version))
            .RequireAuthorization($"{Permissions.ProjectsView}|{Permissions.ProductionView}") // production reads the product it routes
            .WithTags(OrganizationTags.Projects)
            .WithSummary("مشروع واحد (يرجع ETag)");
}
