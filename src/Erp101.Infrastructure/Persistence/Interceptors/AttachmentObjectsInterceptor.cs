using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// A6: when a save deletes <see cref="Attachment"/> rows (an attachment removed, or its owner deleted), the stored objects are deleted
/// after the save has committed, so a rolled-back save never loses a file. A failed object delete is logged, never shown to the user.
/// </summary>
public sealed class AttachmentObjectsInterceptor(IFileStorage storage, ILogger<AttachmentObjectsInterceptor> logger) : SaveChangesInterceptor
{
    private List<string> _keys = [];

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

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await DeleteObjectsAsync(cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        DeleteObjectsAsync(CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _keys = [];

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _keys = [];
        return Task.CompletedTask;
    }

    private void Collect(DbContext? context) =>
        _keys = context is null
            ? []
            : [.. context.ChangeTracker.Entries<Attachment>().Where(e => e.State == EntityState.Deleted).Select(e => e.Entity.StorageKey)];

    private async Task DeleteObjectsAsync(CancellationToken cancellationToken)
    {
        var keys = _keys;
        _keys = [];
        foreach (var key in keys)
        {
            var deleted = await storage.DeleteAsync(key, cancellationToken);
            if (deleted.IsFailure)
            {
                logger.LogWarning("Could not delete stored object {Key}: {Error}", key, deleted.Error.Code);
            }
        }
    }
}
