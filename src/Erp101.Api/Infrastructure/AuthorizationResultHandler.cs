using Erp101.Domain.People;
using Erp101.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Erp101.Api.Infrastructure;

/// <summary>Tells a client that must change its password why it was refused, so it can show that screen.</summary>
internal sealed class AuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult) =>
        authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<PasswordChangedRequirement>().Any() == true
            ? AuthErrors.PasswordChangeRequired.ToProblem().ExecuteAsync(context)
            : _default.HandleAsync(next, context, policy, authorizeResult);
}
