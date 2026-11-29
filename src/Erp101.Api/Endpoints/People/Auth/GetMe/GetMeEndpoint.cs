using Erp101.Infrastructure.Authentication;
using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Auth.Queries.GetMe;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.GetMe;

internal sealed class GetMeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("me", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetMeQuery(), ct)).ToHttpResult())
            .WithMetadata(new AllowWhilePasswordChangeRequired())
            .WithTags(PeopleTags.Auth)
            .WithSummary("المستخدم الحالي وصلاحياته");
}
