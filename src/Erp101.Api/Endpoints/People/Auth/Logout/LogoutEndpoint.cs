using Erp101.Infrastructure.Authentication;
using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Application.Features.People.Auth.Commands.Logout;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.Logout;

internal sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("auth/logout", async (HttpRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                await sender.Send(new LogoutCommand(SessionCookie.Read(request)), ct);
                SessionCookie.Delete(response);
                return Results.NoContent();
            })
            .WithMetadata(new AllowWhilePasswordChangeRequired())
            .WithTags(PeopleTags.Auth)
            .WithSummary("تسجيل الخروج");
}
