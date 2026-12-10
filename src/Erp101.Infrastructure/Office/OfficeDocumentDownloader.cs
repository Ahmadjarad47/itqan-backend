using Erp101.Application.Abstractions.Office;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Office;

/// <summary>
/// O2: the only code that fetches a URL the document server sent. The address must be the configured document server's (scheme, host and port),
/// or the configured public address of it, which is fetched from the internal address instead. Anything else is refused before any request is made.
/// </summary>
public sealed class OfficeDocumentDownloader(IHttpClientFactory clients, OfficeSettings settings, ILogger<OfficeDocumentDownloader> logger) : IOfficeDocumentDownloader
{
    public const string ClientName = "office-docserver";

    public async Task<Result<Stream>> DownloadAsync(string url, long maxBytes, CancellationToken cancellationToken)
    {
        var target = Resolve(url);
        if (target is null)
        {
            logger.LogWarning("Refused an OnlyOffice download from {Url}: it is not the document server's address", url);
            return FileErrors.OfficeCallbackRefused;
        }

        try
        {
            using var client = clients.CreateClient(ClientName);
            using var response = await client.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > maxBytes)
            {
                logger.LogWarning("OnlyOffice download answered {Status} (length {Length})", (int)response.StatusCode, response.Content.Headers.ContentLength);
                return response.Content.Headers.ContentLength > maxBytes ? FileErrors.TooLarge(maxBytes) : FileErrors.OfficeCallbackRefused;
            }

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                {
                    await buffer.DisposeAsync();
                    return FileErrors.TooLarge(maxBytes);
                }

                buffer.Write(chunk, 0, read);
            }

            buffer.Position = 0;
            return buffer;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "OnlyOffice download failed");
            return FileErrors.OfficeCallbackRefused;
        }
    }

    private Uri? Resolve(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || !Uri.TryCreate(settings.DocServerInternalUrl, UriKind.Absolute, out var internalUri))
        {
            return null;
        }

        if (SameOrigin(uri, internalUri))
        {
            return uri;
        }

        if (Uri.TryCreate(settings.DocServerPublicUrl, UriKind.Absolute, out var publicUri) && SameOrigin(uri, publicUri))
        {
            var prefix = publicUri.AbsolutePath.TrimEnd('/');
            if (uri.AbsolutePath.StartsWith(prefix + "/", StringComparison.Ordinal))
            {
                return new Uri(internalUri.GetLeftPart(UriPartial.Authority).TrimEnd('/') + internalUri.AbsolutePath.TrimEnd('/') + uri.AbsolutePath[prefix.Length..] + uri.Query);
            }
        }

        return null;
    }

    private static bool SameOrigin(Uri a, Uri b) =>
        string.Equals(a.Scheme, b.Scheme, StringComparison.OrdinalIgnoreCase) && string.Equals(a.IdnHost, b.IdnHost, StringComparison.OrdinalIgnoreCase) && a.Port == b.Port;
}
