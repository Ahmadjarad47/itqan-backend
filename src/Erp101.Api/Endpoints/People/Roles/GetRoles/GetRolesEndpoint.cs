using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Queries.GetRoles;
using Erp101.Application.Features.People.Roles.Queries.GetRolesFull;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.GetRoles;

internal sealed class GetRolesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("roles", async (ISender sender, CancellationToken ct, string? view = null) =>
            {
                var full = ListView.IsFull(view, out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                return full
                    ? (await sender.Send(new GetRolesFullQuery(), ct)).ToHttpResult()
                    : (await sender.Send(new GetRolesQuery(), ct)).ToHttpResult();
            })
            .WithTags(PeopleTags.Roles)
            .WithSummary("كل الأدوار (المدمجة أولاً) مع عدد الموظفين")
            .WithDescription("view=full: نفس الترتيب، وكل عنصر هو نفس رد GET roles/{id} (الصلاحيات والنسخة version) بدل صف القائمة، فما في حاجة لنداء لكل دور.");
}
