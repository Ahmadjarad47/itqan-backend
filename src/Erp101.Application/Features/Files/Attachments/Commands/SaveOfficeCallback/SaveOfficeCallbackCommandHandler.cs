using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Office;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Commands.SaveOfficeCallback;

internal sealed class SaveOfficeCallbackCommandHandler(
    IApplicationDbContext db, IUnitOfWork unitOfWork, IFileStorage storage, FileLimits limits, IOfficeTokens tokens, IOfficeDocumentDownloader downloader, OfficeSettings office, TimeProvider clock)
    : ICommandHandler<SaveOfficeCallbackCommand>
{
    /// <summary>Statuses of OnlyOffice that carry an edited file: 2 (ready to save, everyone left) and 6 (force-saved while editing).</summary>
    private static bool CarriesFile(int status) => status is 2 or 6;

    public async ValueTask<Result> Handle(SaveOfficeCallbackCommand command, CancellationToken cancellationToken)
    {
        if (!office.Enabled)
        {
            return FileErrors.OfficeNotAvailable;
        }

        var claims = tokens.Verify(command.Token, command.Id, OfficePurpose.Callback);
        var payload = tokens.VerifyCallback(command.BodyToken, command.AuthorizationHeader);
        if (claims is null || payload is null)
        {
            return FileErrors.OfficeTokenInvalid;
        }

        if (!CarriesFile(payload.Status))
        {
            return Result.Success();
        }

        if (string.IsNullOrWhiteSpace(payload.Url))
        {
            return FileErrors.OfficeCallbackRefused;
        }

        var attachment = await db.Attachments.SingleOrDefaultAsync(a => a.Id == command.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var downloaded = await downloader.DownloadAsync(payload.Url, AttachmentRules.MaxBytesFor(attachment.Kind, limits.MaxBytes), cancellationToken); // O2, O3
        if (downloaded.IsFailure)
        {
            return downloaded.Error;
        }

        await using var content = downloaded.Value;
        var replaced = attachment.ReplaceContent(content.Length, limits.MaxBytes, clock.GetUtcNow(), claims.UserId);
        if (replaced.IsFailure)
        {
            return replaced;
        }

        content.Position = 0;
        var stored = await storage.PutAsync(attachment.StorageKey, content, attachment.ContentType, cancellationToken);
        if (stored.IsFailure)
        {
            return stored;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
