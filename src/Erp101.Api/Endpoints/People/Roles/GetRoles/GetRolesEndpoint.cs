using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Queries.GetRoles;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.GetRoles;

internal sealed class GetRolesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("roles", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetRolesQuery(), ct)).ToHttpResult())
            .WithTags(PeopleTags.Roles)
            .WithSummary("كل الأدوار (المدمجة أولاً) مع عدد الموظفين");
}
