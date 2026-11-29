using Erp101.Infrastructure.Authentication;
using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Auth.Queries.GetPermissions;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.GetPermissions;

internal sealed class GetPermissionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("permissions", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetPermissionsQuery(), ct)).ToHttpResult())
            .WithMetadata(new AllowWhilePasswordChangeRequired())
            .WithTags(PeopleTags.Auth)
            .WithSummary("الصلاحيات العشرين مجمّعة بأسمائها العربية");
}
