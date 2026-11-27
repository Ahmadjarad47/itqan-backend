using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Erp101.Infrastructure.Realtime;

/// <summary>
/// The live hub (<c>/hubs/live</c>, spec 09 L1 to L6). Server to client only: it sends <c>changed</c> (see <see cref="LiveMessage"/>).
/// On connecting, a client joins the groups its permissions allow; a change of permission applies when it reconnects.
/// </summary>
[Authorize]
public sealed class LiveHub(IAccessService access) : Hub
{
    public const string ChangedEvent = "changed";

    public override async Task OnConnectedAsync()
    {
        var value = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Context.User?.FindFirstValue("sub");
        if (Guid.TryParse(value, out var employeeId) && await access.GetAsync(employeeId, Context.ConnectionAborted) is { } current)
        {
            foreach (var group in LiveGroups.For(current))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
            }
        }

        await base.OnConnectedAsync();
    }
}
