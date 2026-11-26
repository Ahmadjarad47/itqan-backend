using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Authentication;

/// <summary>Turns a permission key used as a policy name into a policy, so no policy has to be registered by hand.</summary>
internal sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
        policyName.Split(PermissionRequirement.AnyOfSeparator).All(Permissions.IsKnown)
            ? new AuthorizationPolicyBuilder().RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(policyName)).Build()
            : await base.GetPolicyAsync(policyName);
}
