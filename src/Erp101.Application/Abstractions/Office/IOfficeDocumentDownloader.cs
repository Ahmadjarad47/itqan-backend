using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Office;

/// <summary>O2: takes the edited file from the document server — only from its configured address; any other address is refused.</summary>
public interface IOfficeDocumentDownloader
{
    /// <summary>The bytes (at most <paramref name="maxBytes"/>); a refused address or a failed download is a failed <see cref="Result"/>.</summary>
    Task<Result<Stream>> DownloadAsync(string url, long maxBytes, CancellationToken cancellationToken);
}
