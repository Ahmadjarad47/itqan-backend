using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>
/// A cache version must only change once the change is committed. Changed earlier, a read in between would store the old data
/// under the new version, and it would stay until it expired.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class CacheAfterCommitTests(ApiFactory factory)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_inventory_version_changes_only_after_a_commit(bool commit)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();
        Task<string?> VersionAsync() => cache.GetAsync<string>("version:" + CacheAreas.Inventory);
        await scope.ServiceProvider.GetRequiredService<IVersionedCache>().InvalidateAsync(CacheAreas.Inventory);
        var before = await VersionAsync();
        string? during = null;

        await unitOfWork.InTransactionAsync(async token =>
        {
            var card = await db.Materials.OrderBy(m => m.Id).FirstAsync(token);
            db.Entry(card).State = EntityState.Modified;
            await db.SaveChangesAsync(token);
            during = await VersionAsync();
            return commit ? Result.Success() : Result.Failure(Error.Failure("Probe.No", "no"));
        }, CancellationToken.None);

        Assert.Equal(before, during);
        if (commit)
        {
            Assert.NotEqual(before, await VersionAsync());
        }
        else
        {
            Assert.Equal(before, await VersionAsync());
        }
    }
}
