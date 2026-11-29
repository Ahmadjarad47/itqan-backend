using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.IntegrationTests.Probe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>The transaction and lock helpers every race fix is built on.</summary>
[Collection(ApiCollection.Name)]
public sealed class TransactionTests(ApiFactory factory)
{
    [Fact]
    public async Task A_successful_result_commits()
    {
        var id = await RunAsync(async (db, _, ct) =>
        {
            var item = ProbeItem.Create("committed");
            db.Add(item);
            await db.SaveChangesAsync(ct);
            return Result.Success(item.Id);
        });

        Assert.True(await ExistsAsync(id.Value));
    }

    [Fact]
    public async Task A_failed_result_rolls_back_everything_already_saved()
    {
        var saved = Guid.Empty;
        var result = await RunAsync(async (db, _, ct) =>
        {
            var item = ProbeItem.Create("rolled back");
            db.Add(item);
            await db.SaveChangesAsync(ct);
            saved = item.Id;
            return Result.Failure<Guid>(Error.Failure("Probe.No", "no"));
        });

        Assert.True(result.IsFailure);
        Assert.False(await ExistsAsync(saved));
    }

    [Fact]
    public async Task A_lock_outside_a_transaction_is_a_programming_error()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var locks = scope.ServiceProvider.GetRequiredService<IDbLocks>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => locks.LockAsync("probe", null, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => locks.LockRowAsync<ProbeItem>(Guid.NewGuid(), RowLock.Share, CancellationToken.None));
    }

    [Fact]
    public async Task A_row_lock_is_refused_for_a_missing_or_soft_deleted_row()
    {
        var live = ProbeItem.Create("live");
        var deleted = ProbeItem.Create("deleted");
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AddRange(live, deleted);
            await db.SaveChangesAsync();
            db.Remove(deleted);
            await db.SaveChangesAsync();
        }

        var found = await RunAsync(async (_, locks, ct) => Result.Success(new[]
        {
            await locks.LockRowAsync<ProbeItem>(live.Id, RowLock.Share, ct),
            await locks.LockRowAsync<ProbeItem>(deleted.Id, RowLock.Update, ct),
            await locks.LockRowAsync<ProbeItem>(Guid.NewGuid(), RowLock.Update, ct),
        }));

        Assert.Equal([true, false, false], found.Value);
    }

    [Fact]
    public async Task An_advisory_lock_waits_for_the_holder()
    {
        await using var holder = await HeldLock.AdvisoryAsync(factory, "probe:wait", null);

        var waiting = RunAsync(async (_, locks, ct) =>
        {
            await locks.LockAsync("probe:wait", null, ct);
            return Result.Success(true);
        });

        await HeldLock.AssertBlocksAsync(waiting);
        await holder.CommitAsync();
        Assert.True((await waiting).IsSuccess);
    }

    private async Task<Result<T>> RunAsync<T>(Func<ApplicationDbContext, IDbLocks, CancellationToken, Task<Result<T>>> work)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var locks = scope.ServiceProvider.GetRequiredService<IDbLocks>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        return await unitOfWork.InTransactionAsync(ct => work(db, locks, ct), CancellationToken.None);
    }

    private async Task<bool> ExistsAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Set<ProbeItem>().AnyAsync(p => p.Id == id);
    }
}
