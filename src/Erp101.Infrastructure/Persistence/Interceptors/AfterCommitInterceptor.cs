using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// A side effect of a save that must only happen once the change is committed (a live signal, a deleted file, a domain event).
/// A plain save commits by itself, so the work runs right after it. Inside <see cref="ApplicationDbContext.InTransactionAsync{TResult}"/>
/// it is handed to the context, which runs it after the commit and drops it when there is none.
/// </summary>
public abstract class AfterCommitInterceptor<TWork> : SaveChangesInterceptor
{
    private List<TWork> _saving = [];

    /// <summary>What this save will have to do, read from the change tracker before it is saved.</summary>
    protected abstract IEnumerable<TWork> Collect(DbContext context);

    protected abstract Task RunAsync(DbContext context, IReadOnlyList<TWork> work, CancellationToken cancellationToken);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        _saving = eventData.Context is { } context ? [.. Collect(context)] : [];
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        _saving = eventData.Context is { } context ? [.. Collect(context)] : [];
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        DispatchAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await DispatchAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _saving = [];

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _saving = [];
        return Task.CompletedTask;
    }

    private async Task DispatchAsync(DbContext? context, CancellationToken cancellationToken)
    {
        var work = _saving;
        _saving = [];
        if (context is null || work.Count == 0)
        {
            return;
        }

        if (context is ApplicationDbContext { Database.CurrentTransaction: not null } transactional)
        {
            // The change is committed when this runs, so a request that was cancelled by then must not stop the work.
            transactional.RunAfterCommit(() => RunAsync(context, work, CancellationToken.None));
            return;
        }

        await RunAsync(context, work, cancellationToken);
    }
}
