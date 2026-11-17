using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Programs.Queries.GetProgramById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Programs.GetProgramById;

internal sealed class GetProgramByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("programs/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetProgramByIdQuery(id), ct)).ToETagResult(response, p => p.Version))
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Programs)
            .WithSummary("برنامج واحد (يرجع ETag)");
}
