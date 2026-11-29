using Erp101.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Erp101.Infrastructure.Authentication;

internal sealed class PasswordChangedHandler(IAccessService access, IHttpContextAccessor http)
    : AuthorizationHandler<PasswordChangedRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PasswordChangedRequirement requirement)
    {
        if (http.HttpContext?.GetEndpoint()?.Metadata.GetMetadata<AllowWhilePasswordChangeRequired>() is not null)
        {
            context.Succeed(requirement);
            return;
        }

        if (await AccessResolver.GetAsync(http.HttpContext, access) is { MustChangePassword: false })
        {
            context.Succeed(requirement);
        }
    }
}
