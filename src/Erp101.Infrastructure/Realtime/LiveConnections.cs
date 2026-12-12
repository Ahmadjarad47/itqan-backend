using System.Collections.Concurrent;
using Erp101.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.SignalR;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Realtime;

/// <summary>
/// The live connections of this instance, by employee. A hub connection keeps the groups it joined when it opened, so when
/// someone's access changes (deactivation, password, role or permissions) their connections are closed; a client that may
/// still connect comes back with fresh groups. The notice travels through Redis to every instance.
/// </summary>
public sealed class LiveConnections(IConnectionMultiplexer redis) : IAccessChangeNotifier, IDisposable
{
    private static readonly RedisChannel Channel = RedisChannel.Literal("erp101:live:access-changed");

    private const string CloseAll = "*";

    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, HubCallerContext>> _open = new();
    private readonly SemaphoreSlim _subscribing = new(1, 1);
    private bool _subscribed;

    public async Task AddAsync(Guid employeeId, HubCallerContext connection)
    {
        await SubscribeAsync();
        _open.GetOrAdd(employeeId, _ => new ConcurrentDictionary<string, HubCallerContext>())[connection.ConnectionId] = connection;
    }

    public void Remove(Guid employeeId, string connectionId)
    {
        if (_open.TryGetValue(employeeId, out var connections))
        {
            connections.TryRemove(connectionId, out _);
        }
    }

    public Task AccessChangedAsync(Guid employeeId) => redis.GetSubscriber().PublishAsync(Channel, employeeId.ToString());

    /// <summary>Spec 20, B9: ends every live connection of every instance (a restore is starting); clients come back when the system does.</summary>
    public Task CloseAllAsync() => redis.GetSubscriber().PublishAsync(Channel, CloseAll);

    public void Dispose() => _subscribing.Dispose();

    private async Task SubscribeAsync()
    {
        if (_subscribed)
        {
            return;
        }

        await _subscribing.WaitAsync();
        try
        {
            if (!_subscribed)
            {
                await redis.GetSubscriber().SubscribeAsync(Channel, (_, value) => Close((string?)value));
                _subscribed = true;
            }
        }
        finally
        {
            _subscribing.Release();
        }
    }

    private void Close(string? value)
    {
        if (value == CloseAll)
        {
            foreach (var connected in _open.Keys.ToList())
            {
                Close(connected.ToString());
            }

            return;
        }

        if (Guid.TryParse(value, out var employeeId) && _open.TryRemove(employeeId, out var connections))
        {
            foreach (var connection in connections.Values)
            {
                connection.Abort();
            }
        }
    }
}
