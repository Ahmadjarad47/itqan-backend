using Erp101.Infrastructure.Persistence.Locking;
using Npgsql;

namespace Erp101.IntegrationTests.Infrastructure;

/// <summary>
/// A lock held on a connection of its own, so a race test is deterministic: take the lock the code under test needs,
/// start the request, see that it waits, change the data, commit, and check the request's answer.
/// </summary>
public sealed class HeldLock : IAsyncDisposable
{
    private readonly NpgsqlConnection _connection;
    private NpgsqlTransaction? _transaction;

    private HeldLock(NpgsqlConnection connection, NpgsqlTransaction transaction) => (_connection, _transaction) = (connection, transaction);

    public static async Task<HeldLock> AdvisoryAsync(ApiFactory factory, string resource, Guid? id)
    {
        var held = await BeginAsync(factory);
        await held.ExecuteAsync("SELECT pg_advisory_xact_lock(@p0)", DbLocks.Key(resource, id));
        return held;
    }

    /// <summary><paramref name="table"/> is schema qualified, for example <c>inventory.materials</c>.</summary>
    public static async Task<HeldLock> RowAsync(ApiFactory factory, string table, Guid id)
    {
        var held = await BeginAsync(factory);
        await held.ExecuteAsync($"SELECT 1 FROM {table} WHERE id = @p0 FOR UPDATE", id);
        return held;
    }

    public async Task ExecuteAsync(string sql, params object[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, _connection, _transaction);
        for (var i = 0; i < parameters.Length; i++)
        {
            command.Parameters.AddWithValue($"p{i}", parameters[i]);
        }

        await command.ExecuteNonQueryAsync();
    }

    public static async Task AssertBlocksAsync(Task other)
    {
        var first = await Task.WhenAny(other, Task.Delay(TimeSpan.FromMilliseconds(700)));
        Assert.False(first == other, "The operation did not wait for the lock.");
    }

    public async Task CommitAsync()
    {
        await _transaction!.CommitAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
        }

        await _connection.DisposeAsync();
    }

    private static async Task<HeldLock> BeginAsync(ApiFactory factory)
    {
        var connection = new NpgsqlConnection(factory.DatabaseConnectionString);
        await connection.OpenAsync();
        return new HeldLock(connection, await connection.BeginTransactionAsync());
    }
}
