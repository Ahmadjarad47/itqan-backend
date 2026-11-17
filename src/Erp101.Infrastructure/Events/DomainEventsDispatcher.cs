using System.Collections.Concurrent;
using System.Reflection;
using Erp101.Application.Abstractions.Events;
using Erp101.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Events;

/// <summary>Resolves every <see cref="IDomainEventHandler{TEvent}"/> for each event and runs them in order.</summary>
public sealed class DomainEventsDispatcher(IServiceProvider serviceProvider)
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, MethodInfo Handle)> Cache = new();

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            var (handlerType, handle) = Cache.GetOrAdd(domainEvent.GetType(), static eventType =>
            {
                var type = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
                return (type, type.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle))!);
            });

            foreach (var handler in serviceProvider.GetServices(handlerType))
            {
                await (Task)handle.Invoke(handler, [domainEvent, cancellationToken])!;
            }
        }
    }
}
