using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModelById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.GetProjectModelById;

internal sealed class GetProjectModelByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("models/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetProjectModelByIdQuery(id), ct)).ToETagResult(response, m => m.Version))
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Models)
            .WithSummary("موديل واحد مع وحداته (يرجع ETag)");
}
