using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Common;

internal static class AttachmentMapping
{
    public static AttachmentResponse ToResponse(this Attachment a, IReadOnlyDictionary<Guid, string> names) => new(
        a.Id, a.OwnerType, a.OwnerId, a.SubKey, a.Kind, a.FileName, a.ContentType, a.Size, a.UploadedBy,
        a.UploadedBy is { } by ? names.GetValueOrDefault(by) : null, a.CreatedAt, a.Version, a.SubId, a.FolderId, a.PreviewStatus);

    /// <summary>The names of the people who uploaded the given files.</summary>
    public static async Task<Dictionary<Guid, string>> UploaderNamesAsync(IApplicationDbContext db, IEnumerable<Attachment> attachments, CancellationToken cancellationToken)
    {
        var ids = attachments.Where(a => a.UploadedBy != null).Select(a => a.UploadedBy!.Value).Distinct().ToList();
        return await db.Employees.AsNoTracking().Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
    }
}
