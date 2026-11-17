using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Authentication;

/// <summary>Requires one of the 20 permissions, e.g. <c>.RequireAuthorization("admin.users")</c>.</summary>
public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
