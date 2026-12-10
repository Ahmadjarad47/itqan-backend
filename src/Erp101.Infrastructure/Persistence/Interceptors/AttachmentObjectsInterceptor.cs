using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Persistence.Interceptors;

/// <summary>
/// A6: when a save deletes <see cref="Attachment"/> rows (an attachment removed, or its owner deleted), the stored objects are deleted
/// after the save has committed, so a rolled-back save never loses a file. A failed object delete is logged, never shown to the user.
/// </summary>
public sealed class AttachmentObjectsInterceptor(IFileStorage storage, ILogger<AttachmentObjectsInterceptor> logger)
    : AfterCommitInterceptor<string>
{
    protected override IEnumerable<string> Collect(DbContext context) =>
        context.ChangeTracker.Entries<Attachment>().Where(IsBeingDeleted).SelectMany(e => e.Entity.PreviewKey is { } preview ? new[] { e.Entity.StorageKey, preview } : [e.Entity.StorageKey]);

    // SoftDeleteInterceptor runs first, so a removed row arrives here as an update that sets IsDeleted. The row stays (the
    // record of who uploaded what), the bytes go.
    private static bool IsBeingDeleted(EntityEntry<Attachment> entry) =>
        entry.State == EntityState.Deleted
        || (entry.State == EntityState.Modified && entry.Entity.IsDeleted && entry.Property(a => a.IsDeleted).OriginalValue is false);

    protected override async Task RunAsync(DbContext context, IReadOnlyList<string> work, CancellationToken cancellationToken)
    {
        foreach (var key in work)
        {
            var deleted = await storage.DeleteAsync(key, cancellationToken);
            if (deleted.IsFailure)
            {
                logger.LogWarning("Could not delete stored object {Key}: {Error}", key, deleted.Error.Code);
            }
        }
    }
}
