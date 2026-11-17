using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Programs.Queries.GetPrograms;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Programs.GetPrograms;

internal sealed class GetProgramsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("programs", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProgramsQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Programs)
            .WithSummary("كل البرامج مرتبة بالرمز، مع عدد المشاريع");
}
