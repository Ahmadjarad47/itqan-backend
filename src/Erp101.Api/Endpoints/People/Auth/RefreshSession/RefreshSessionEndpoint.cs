using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application.Features.People.Auth.Commands.RefreshSession;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.RefreshSession;

internal sealed class RefreshSessionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("auth/refresh", async (HttpRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                SessionCookie.Read(request) is { Length: > 0 } token
                    ? (await sender.Send(new RefreshSessionCommand(token), ct)).ToSessionResult(response)
                    : AuthErrors.InvalidRefreshToken.ToProblem())
            .AllowAnonymous()
            .RequireRateLimiting(SessionCookie.RefreshRateLimitPolicy)
            .WithTags(PeopleTags.Auth)
            .WithSummary("تجديد الجلسة")
            .WithDescription("يستبدل refresh token (من الـ cookie) بواحد جديد. استعمال توكن قديم مرة ثانية يلغي كل جلسات المستخدم.");
}
