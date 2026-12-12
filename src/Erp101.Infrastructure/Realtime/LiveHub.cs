using System.Security.Claims;
using Erp101.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Erp101.Infrastructure.Realtime;

/// <summary>
/// The live hub (<c>/hubs/live</c>, spec 09 L1 to L6). Server to client only: it sends <c>changed</c> (see <see cref="LiveMessage"/>).
/// On connecting, a client joins the groups its permissions allow. When its access changes, or its access token expires, the
/// connection is closed and a reconnect starts from the current access.
/// </summary>
[Authorize]
public sealed class LiveHub(IAccessService access, LiveConnections connections) : Hub
{
    public const string ChangedEvent = "changed";

    /// <summary>Spec 20, B9: sent to every client just before a restore ends its connection.</summary>
    public const string MaintenanceEvent = "maintenance";

    public override async Task OnConnectedAsync()
    {
        if (EmployeeId() is { } employeeId)
        {
            // Registered before the access is read: a change from here on closes this connection.
            await connections.AddAsync(employeeId, Context);
            if (await access.GetAsync(employeeId, Context.ConnectionAborted) is not { IsActive: true } current)
            {
                Context.Abort();
                return;
            }

            foreach (var group in LiveGroups.For(current))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
            }
        }

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (EmployeeId() is { } employeeId)
        {
            connections.Remove(employeeId, Context.ConnectionId);
        }

        return base.OnDisconnectedAsync(exception);
    }

    private Guid? EmployeeId()
    {
        var value = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Context.User?.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
