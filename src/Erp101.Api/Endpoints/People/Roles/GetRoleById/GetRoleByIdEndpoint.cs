using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Roles.Queries.GetRoleById;
using Mediator;

namespace Erp101.Api.Endpoints.People.Roles.GetRoleById;

internal sealed class GetRoleByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("roles/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetRoleByIdQuery(id), ct)).ToETagResult(response, r => r.Version))
            .WithTags(PeopleTags.Roles)
            .WithSummary("دور واحد مع صلاحياته (يرجع ETag)");
}
