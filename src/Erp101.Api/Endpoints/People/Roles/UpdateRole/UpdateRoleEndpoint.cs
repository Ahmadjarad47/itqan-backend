using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Commands.UpdateRole;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.UpdateRole;

internal sealed class UpdateRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("roles/{id:guid}", async (Guid id, UpdateRoleRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateRoleCommand(id, request.Name, request.Description, request.Color, version), ct))
                    .ToETagResult(http.Response, r => r.Version);
            })
            .RequireAuthorization(Permissions.AdminRoles)
            .WithTags(PeopleTags.Roles)
            .WithSummary("تعديل اسم الدور ووصفه ولونه (If-Match)");
}
