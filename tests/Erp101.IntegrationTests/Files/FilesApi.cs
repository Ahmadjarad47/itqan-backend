using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Helpers over the part 09 endpoints.</summary>
internal static class FilesApi
{
    public static byte[] Bytes(int length, byte seed = 7) => [.. Enumerable.Range(0, length).Select(i => (byte)((i * 31) + seed))];

    public static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client, string ownerType, Guid ownerId, string fileName, byte[]? bytes = null, string? kind = null, string? subKey = null, string contentType = "application/pdf")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes ?? Bytes(2048));
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        form.Add(new StringContent(ownerType), "ownerType");
        form.Add(new StringContent(ownerId.ToString()), "ownerId");
        if (subKey is not null)
        {
            form.Add(new StringContent(subKey), "subKey");
        }

        if (kind is not null)
        {
            form.Add(new StringContent(kind), "kind");
        }

        return await client.PostAsync(U("/api/v1/files"), form);
    }

    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> UploadedAsync(
        HttpClient client, string ownerType, Guid ownerId, string fileName, byte[]? bytes = null, string? kind = null, string? subKey = null)
    {
        var response = await UploadAsync(client, ownerType, ownerId, fileName, bytes, kind, subKey);
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"upload {fileName} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    public static async Task<JsonElement> ListAsync(HttpClient client, string ownerType, Guid ownerId, string? subKey = null)
    {
        var response = await client.GetAsync(U($"/api/v1/files?ownerType={ownerType}&ownerId={ownerId}" + (subKey is null ? string.Empty : $"&subKey={subKey}")));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
