using Erp101.Application.Abstractions.Caching;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Caching;

/// <summary>
/// After a change commits, starts a new version of every cache area it touched. Hooked on the save itself, so no command can
/// forget it, and run after the commit, so no read can store the old data under the new version. A failure is logged and never
/// fails the save; entries then expire on their own.
/// </summary>
internal sealed class CacheInvalidationInterceptor(IVersionedCache cache, ILogger<CacheInvalidationInterceptor> logger)
    : AfterCommitInterceptor<string>
{
    private static readonly string InventoryNamespace = typeof(Material).Namespace!;

    protected override IEnumerable<string> Collect(DbContext context) =>
        context.ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .SelectMany(entry => AreasOf(entry.Metadata.ClrType))
            .Distinct();

    protected override async Task RunAsync(DbContext context, IReadOnlyList<string> work, CancellationToken cancellationToken)
    {
        foreach (var area in work.Distinct())
        {
            try
            {
                // Not the request's token: the data is already committed, so the old entries must go even if the client left.
                await cache.InvalidateAsync(area, CancellationToken.None);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Could not invalidate the {Area} cache", area);
            }
        }
    }

    private static IEnumerable<string> AreasOf(Type entity)
    {
        if (entity == typeof(PurchaseRequest) || entity == typeof(PurchaseStage) || entity == typeof(SupplierContact)
            || entity == typeof(SupplierQuote) || entity == typeof(PurchaseAward))
        {
            yield return CacheAreas.Purchases;
        }
        else if (entity.Namespace == InventoryNamespace)
        {
            yield return CacheAreas.Inventory;
        }
        else if (entity == typeof(Project) || entity == typeof(BomNode))
        {
            yield return CacheAreas.Organization;
            if (entity == typeof(BomNode))
            {
                yield return CacheAreas.Production; // operation rows show their node's name
            }
        }
        else if (entity == typeof(RoutingOperation))
        {
            yield return CacheAreas.Production;
        }
        else if (entity == typeof(WorkTask) || entity == typeof(TaskEvent) || entity == typeof(TaskProgressEntry))
        {
            yield return CacheAreas.Tasks;
        }
    }
}
