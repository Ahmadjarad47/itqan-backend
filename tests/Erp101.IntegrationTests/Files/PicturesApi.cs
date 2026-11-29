using System.Net.Http.Headers;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Helpers over the part 10 endpoints (component pictures).</summary>
internal static class PicturesApi
{
    /// <summary>Only the first bytes are checked (spec 10, I1), so a signature plus filler is enough.</summary>
    public static byte[] Png(int length, byte seed = 3) =>
        [.. new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.Concat(Enumerable.Range(0, length - 8).Select(i => (byte)((i * 17) + seed)))];

    public static byte[] Webp(int length, byte seed = 3) =>
        [.. "RIFF"u8.ToArray(), 1, 2, 3, 4, .. "WEBP"u8.ToArray(), .. Enumerable.Range(0, length - 12).Select(i => (byte)((i * 17) + seed))];

    public static async Task<HttpResponseMessage> PutImageAsync(
        HttpClient client, Guid nodeId, EntityTagHeaderValue? etag, string fileName = "part.png", byte[]? bytes = null, string contentType = "image/png")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes ?? Png(1500));
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        using var request = new HttpRequestMessage(HttpMethod.Put, U($"/api/v1/nodes/{nodeId}/image")) { Content = form };
        if (etag is not null)
        {
            request.Headers.IfMatch.Add(etag);
        }

        return await client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> DeleteImageAsync(HttpClient client, Guid nodeId, EntityTagHeaderValue? etag) =>
        SendAsync(client, HttpMethod.Delete, $"/api/v1/nodes/{nodeId}/image", etag);

    public static Task<HttpResponseMessage> GetImageAsync(HttpClient client, Guid nodeId, string? ifNoneMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, U($"/api/v1/nodes/{nodeId}/image"));
        if (ifNoneMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
        }

        return client.SendAsync(request);
    }
}
