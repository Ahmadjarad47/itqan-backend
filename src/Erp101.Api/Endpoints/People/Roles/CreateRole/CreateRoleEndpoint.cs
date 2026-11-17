using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Commands.CreateRole;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.CreateRole;

internal sealed class CreateRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("roles", async (CreateRoleRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateRoleCommand(request.Name, request.Description, request.Color, request.CopyFromRoleId), ct))
                    .ToCreatedETagResult(response, r => r.Version, r => $"/api/v1/roles/{r.Id}"))
            .RequireAuthorization(Permissions.AdminRoles)
            .WithTags(PeopleTags.Roles)
            .WithSummary("إنشاء دور")
            .WithDescription("الصلاحيات تُنسخ من copyFromRoleId إذا أُرسل، وإلا dashboard.view فقط.");
}
