using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Storage;

/// <summary>
/// V1: makes the DXF copy of one pending DWG. In one transaction it takes the oldest pending row with <c>FOR UPDATE SKIP LOCKED</c> (so several API
/// instances never convert the same file, and a crashed one leaves the row pending), reads the object, converts it, stores <c>&lt;key&gt;.dxf</c> and marks
/// the row ready — or failed when the file cannot be converted. If the object store is down nothing changes and the row stays pending.
/// </summary>
public sealed class DwgPreviewProcessor(ApplicationDbContext db, IFileStorage storage, IDwgConverter converter, ILogger<DwgPreviewProcessor> logger)
{
    public const string PreviewContentType = "application/dxf";

    public async Task<DwgPreviewOutcome> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var outcome = DwgPreviewOutcome.Idle;
        await db.InTransactionAsync(async token =>
        {
            outcome = DwgPreviewOutcome.Idle;
            var ids = await db.Database
                .SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM files.attachments WHERE preview_status = 'pending' AND is_deleted = false ORDER BY created_at, id LIMIT 1 FOR UPDATE SKIP LOCKED")
                .ToListAsync(token);
            if (ids.Count == 0)
            {
                return Result.Success();
            }

            var attachment = await db.Attachments.SingleAsync(a => a.Id == ids[0], token);
            var opened = await storage.OpenReadAsync(attachment.StorageKey, token);
            if (opened.IsFailure && opened.Error.Type != ErrorType.NotFound)
            {
                outcome = DwgPreviewOutcome.StorageUnavailable;
                return Result.Failure(opened.Error); // rolled back: still pending
            }

            outcome = DwgPreviewOutcome.Processed;
            if (opened.IsFailure)
            {
                logger.LogWarning("The DWG {Id} has no stored object; no preview", attachment.Id);
                attachment.MarkPreviewFailed();
                await db.SaveChangesAsync(token);
                return Result.Success();
            }

            await using var dwg = opened.Value;
            var converted = await converter.ConvertToDxfAsync(dwg, token);
            if (converted.IsFailure)
            {
                logger.LogWarning("DWG {Id} could not be converted: {Error}", attachment.Id, converted.Error.Code);
                attachment.MarkPreviewFailed();
                await db.SaveChangesAsync(token);
                return Result.Success();
            }

            await using var dxf = converted.Value;
            var key = attachment.StorageKey + ".dxf";
            var stored = await storage.PutAsync(key, dxf, PreviewContentType, token);
            if (stored.IsFailure)
            {
                outcome = DwgPreviewOutcome.StorageUnavailable;
                return stored;
            }

            attachment.MarkPreviewReady(key);
            await db.SaveChangesAsync(token);
            return Result.Success();
        }, cancellationToken);
        return outcome;
    }
}
