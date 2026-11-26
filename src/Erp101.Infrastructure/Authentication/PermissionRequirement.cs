using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// Requires one of the 20 permissions, e.g. <c>.RequireAuthorization("admin.users")</c>. Several joined with <c>|</c>
/// (<c>"procurement.manage|inventory.manage"</c>) mean any of them.
/// </summary>
public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public const char AnyOfSeparator = '|';

    public string Permission { get; } = permission;

    /// <summary>The permissions that satisfy the requirement (one is enough).</summary>
    public IReadOnlyList<string> AnyOf { get; } = permission.Split(AnyOfSeparator);
}
