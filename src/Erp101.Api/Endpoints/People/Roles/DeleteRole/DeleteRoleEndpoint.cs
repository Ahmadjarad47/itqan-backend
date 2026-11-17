using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Commands.DeleteRole;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.DeleteRole;

internal sealed class DeleteRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("roles/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteRoleCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.AdminRoles)
            .WithTags(PeopleTags.Roles)
            .WithSummary("حذف دور (If-Match)، ممنوع للأدوار المدمجة أو إذا عليه موظفين");
}
