using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Commands.SetRolePermissions;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.SetRolePermissions;

internal sealed class SetRolePermissionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("roles/{id:guid}/permissions", async (Guid id, SetRolePermissionsRequest request, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new SetRolePermissionsCommand(id, request.Permissions, version), ct))
                    .ToETagResult(http.Response, r => r.Version);
            })
            .RequireAuthorization(Permissions.AdminRoles)
            .WithTags(PeopleTags.Roles)
            .WithSummary("تحديد صلاحيات الدور (If-Match)")
            .WithDescription("يسري فوراً على كل موظفي الدور. صلاحيات دور مدير النظام ثابتة.");
}
