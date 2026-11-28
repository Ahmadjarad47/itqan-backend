using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp101.IntegrationTests.Infrastructure;

/// <summary>
/// Counts the SQL statements the API sends while a measurement is open, so a test can prove a list does not query once per row.
/// Tests of the "api" collection run one at a time, and nothing else sends statements between a request and its answer.
/// </summary>
public sealed class QueryCounter : DbCommandInterceptor
{
    private int _count;
    private volatile bool _counting;

    /// <summary>Runs <paramref name="action"/> and returns how many statements the database received meanwhile.</summary>
    public async Task<int> MeasureAsync(Func<Task> action)
    {
        _count = 0;
        _counting = true;
        try
        {
            await action();
        }
        finally
        {
            _counting = false;
        }

        return _count;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Count();
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Count();
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Count();
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Count();
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Count();
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Count();
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Count()
    {
        if (_counting)
        {
            Interlocked.Increment(ref _count);
        }
    }
}
