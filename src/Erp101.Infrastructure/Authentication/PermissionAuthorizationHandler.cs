using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// Checks the permission against the employee's current access (Redis, refreshed on every change),
/// so revoking a permission takes effect on the next request.
/// </summary>
internal sealed class PermissionAuthorizationHandler(IAccessService access, IHttpContextAccessor http)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        UserAccess? current = await AccessResolver.GetAsync(http.HttpContext, access);
        if (current is not null && current.Has(requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}
