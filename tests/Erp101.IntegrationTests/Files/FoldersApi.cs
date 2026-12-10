using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Helpers over the part 18 endpoints (component folders).</summary>
internal static class FoldersApi
{
    public static Task<HttpResponseMessage> CreateFolderAsync(HttpClient client, Guid ownerId, string name, Guid? parentId = null, string ownerType = "bom-node") =>
        client.PostAsJsonAsync(U("/api/v1/folders"), new { ownerType, ownerId, parentId, name });

    public static async Task<(Guid Id, EntityTagHeaderValue ETag)> FolderAsync(HttpClient client, Guid ownerId, string name, Guid? parentId = null)
    {
        var response = await CreateFolderAsync(client, ownerId, name, parentId);
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"folder {name} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return ((await response.JsonAsync()).GetProperty("id").GetGuid(), response.Headers.ETag!);
    }

    public static async Task<JsonElement> FoldersAsync(HttpClient client, Guid ownerId)
    {
        var response = await client.GetAsync(U($"/api/v1/folders?ownerType=bom-node&ownerId={ownerId}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static async Task<JsonElement> FilesInAsync(HttpClient client, Guid ownerId, Guid? folderId = null, bool all = false)
    {
        var response = await client.GetAsync(U($"/api/v1/files?ownerType=bom-node&ownerId={ownerId}" + (folderId is null ? string.Empty : $"&folderId={folderId}") + (all ? "&all=true" : string.Empty)));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    public static async Task<HttpResponseMessage> UploadToFolderAsync(HttpClient client, Guid ownerId, string fileName, Guid? folderId, string? kind = null)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(FilesApi.Bytes(300));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        form.Add(new StringContent("bom-node"), "ownerType");
        form.Add(new StringContent(ownerId.ToString()), "ownerId");
        if (folderId is not null)
        {
            form.Add(new StringContent(folderId.ToString()!), "folderId");
        }

        if (kind is not null)
        {
            form.Add(new StringContent(kind), "kind");
        }

        return await client.PostAsync(U("/api/v1/files"), form);
    }

    public static Task<HttpResponseMessage> MoveFolderAsync(HttpClient client, Guid id, EntityTagHeaderValue? etag, Guid? parentId) =>
        SendAsync(client, HttpMethod.Post, $"/api/v1/folders/{id}/move", etag, new { parentId });

    public static Task<HttpResponseMessage> MoveFileAsync(HttpClient client, Guid id, EntityTagHeaderValue? etag, Guid? folderId) =>
        SendAsync(client, HttpMethod.Post, $"/api/v1/files/{id}/move", etag, new { folderId });
}
