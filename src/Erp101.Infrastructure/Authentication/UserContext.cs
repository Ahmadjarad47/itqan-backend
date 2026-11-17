using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Http;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// Reads the current employee from the JWT claims of the HTTP request.
/// Identity and token issuing are added in migration phase 1 (SYSTEM-DESIGN.md §7).
/// </summary>
public sealed class UserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public Guid? UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }
}
