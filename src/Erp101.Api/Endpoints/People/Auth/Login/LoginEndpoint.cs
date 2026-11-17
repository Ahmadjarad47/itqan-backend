using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Application.Features.People.Auth.Commands.Login;
using Mediator;

namespace Erp101.Api.Endpoints.People.Auth.Login;

internal sealed class LoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("auth/login", async (LoginRequest request, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new LoginCommand(request.Email, request.Password), ct)).ToSessionResult(response))
            .AllowAnonymous()
            .RequireRateLimiting(SessionCookie.RateLimitPolicy)
            .WithTags(PeopleTags.Auth)
            .WithSummary("تسجيل الدخول بالبريد وكلمة السر")
            .WithDescription("يرجع access token (15 دقيقة) في الجسم، و refresh token (7 أيام) في cookie HttpOnly. القفل بعد 5 محاولات خاطئة.");
}
