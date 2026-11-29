using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Turns every delete of an <see cref="Entity"/> into an update that sets <c>IsDeleted</c>, so no business row is ever
/// physically removed. Must run first: later interceptors (audit, live updates, stored files) see the soft delete.
/// </summary>
public sealed class SoftDeleteInterceptor(IUserContext userContext, TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Convert(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Convert(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Convert(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var userId = userContext.UserId;

        foreach (var entry in context.ChangeTracker.Entries<Entity>().Where(e => e.State == EntityState.Deleted).ToList())
        {
            entry.State = EntityState.Modified;
            entry.Entity.MarkDeleted(now, userId);
        }
    }
}
