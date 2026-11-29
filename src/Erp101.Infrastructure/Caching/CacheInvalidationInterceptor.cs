using Erp101.Application.Abstractions.Caching;
using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Caching;

/// <summary>
/// After a save commits, starts a new version of every cache area it touched. Hooked on the save itself, so no command can
/// forget it. A failure is logged and never fails the save; entries then expire on their own.
/// </summary>
internal sealed class CacheInvalidationInterceptor(IVersionedCache cache, ILogger<CacheInvalidationInterceptor> logger) : SaveChangesInterceptor
{
    private static readonly string InventoryNamespace = typeof(Material).Namespace!;
    private HashSet<string> _changed = [];

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await PublishAsync();
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        PublishAsync().GetAwaiter().GetResult(); // only the synchronous SaveChanges, which the application does not call
        return base.SavedChanges(eventData, result);
    }

    private void Collect(DbContext? context) =>
        _changed = context is null
            ? []
            : [.. context.ChangeTracker.Entries()
                .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(entry => AreaOf(entry.Metadata.ClrType))
                .OfType<string>()];

    private static string? AreaOf(Type entity) =>
        entity == typeof(PurchaseRequest) || entity == typeof(SupplierContact) || entity == typeof(SupplierQuote) ? CacheAreas.Purchases
        : entity.Namespace == InventoryNamespace ? CacheAreas.Inventory
        : null;

    private async Task PublishAsync()
    {
        var changed = _changed;
        _changed = [];
        foreach (var area in changed)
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
}
