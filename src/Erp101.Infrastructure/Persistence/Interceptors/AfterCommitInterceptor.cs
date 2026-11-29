using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// A side effect of a save that must only happen once the change is committed (a live signal, a deleted file, a domain event).
/// A plain save commits by itself, so the work runs right after it. Inside an explicit transaction the work is kept until the
/// transaction commits, and dropped when it does not.
/// </summary>
public abstract class AfterCommitInterceptor<TWork> : SaveChangesInterceptor, IDbTransactionInterceptor
{
    private readonly List<TWork> _saved = [];
    private List<TWork> _saving = [];

    /// <summary>What this save will have to do, read from the change tracker before it is saved.</summary>
    protected abstract IEnumerable<TWork> Collect(DbContext context);

    protected abstract Task RunAsync(DbContext context, IReadOnlyList<TWork> work, CancellationToken cancellationToken);

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Begin(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Begin(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Keep();
        if (eventData.Context is { Database.CurrentTransaction: null } context)
        {
            FlushAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        }

        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Keep();
        if (eventData.Context is { Database.CurrentTransaction: null } context)
        {
            await FlushAsync(context, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _saving = [];

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _saving = [];
        return Task.CompletedTask;
    }

    // A new transaction starts clean: an attempt that failed with an exception raises no rollback event.
    public DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        _saved.Clear();
        return result;
    }

    public ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        _saved.Clear();
        return ValueTask.FromResult(result);
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        if (eventData.Context is { } context)
        {
            FlushAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    // The change is committed by now, so a request that was cancelled must not stop the work.
    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default) =>
        eventData.Context is { } context ? FlushAsync(context, CancellationToken.None) : Task.CompletedTask;

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => _saved.Clear();

    public Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        _saved.Clear();
        return Task.CompletedTask;
    }

    private void Begin(DbContext? context)
    {
        if (context is null)
        {
            _saving = [];
            return;
        }

        if (context.Database.CurrentTransaction is null)
        {
            _saved.Clear();
        }

        _saving = [.. Collect(context)];
    }

    private void Keep()
    {
        _saved.AddRange(_saving);
        _saving = [];
    }

    private async Task FlushAsync(DbContext context, CancellationToken cancellationToken)
    {
        if (_saved.Count == 0)
        {
            return;
        }

        var work = _saved.ToList();
        _saved.Clear();
        await RunAsync(context, work, cancellationToken);
    }
}
