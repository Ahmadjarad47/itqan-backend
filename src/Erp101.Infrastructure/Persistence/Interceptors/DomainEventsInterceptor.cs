using Erp101.Domain.Common;
using Erp101.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Collects domain events raised by tracked entities and dispatches them once the
/// transaction has been committed, so handlers never see uncommitted data.
/// </summary>
public sealed class DomainEventsInterceptor(DomainEventsDispatcher dispatcher) : AfterCommitInterceptor<IDomainEvent>
{
    protected override IEnumerable<IDomainEvent> Collect(DbContext context)
    {
        var entities = context.ChangeTracker.Entries<Entity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        var events = entities.SelectMany(e => e.DomainEvents).ToList();
        entities.ForEach(e => e.ClearDomainEvents());

        return events;
    }

    protected override Task RunAsync(DbContext context, IReadOnlyList<IDomainEvent> work, CancellationToken cancellationToken) =>
        dispatcher.DispatchAsync(work, cancellationToken);
}
