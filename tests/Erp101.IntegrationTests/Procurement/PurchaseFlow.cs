using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Procurement;

/// <summary>One purchase request under test: keeps its current ETag, so each change is sent with the version the last one returned.</summary>
internal sealed class PurchaseFlow(HttpClient client, Guid id, EntityTagHeaderValue etag)
{
    public Guid Id { get; } = id;

    public EntityTagHeaderValue ETag { get; private set; } = etag;

    /// <summary>Sends a change to <c>/api/v1/purchases/{id}{suffix}</c> with the current ETag; keeps the new ETag when it succeeds.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string suffix, object? body = null)
    {
        var response = await SendAsync(method, suffix, ETag, body);
        if (response.IsSuccessStatusCode && response.Headers.ETag is { } next)
        {
            ETag = next;
        }

        return response;
    }

    /// <summary>Sends with an explicit ETag (for stale-version checks); never updates the kept one.</summary>
    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string suffix, EntityTagHeaderValue etag, object? body = null) =>
        Erp101.IntegrationTests.Organization.OrganizationApi.SendAsync(client, method, $"/api/v1/purchases/{Id}{suffix}", etag, body);

    /// <summary>Like <see cref="SendAsync(HttpMethod, string, object?)"/> but expects success and returns the body.</summary>
    public async Task<JsonElement> OkAsync(HttpMethod method, string suffix, object? body = null)
    {
        var response = await SendAsync(method, suffix, body);
        Assert.True(response.IsSuccessStatusCode, $"{method} {suffix} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }

    public Task<HttpResponseMessage> StageAsync(string key, bool done = true, string? date = null, string? startDate = null, string? note = null) =>
        SendAsync(HttpMethod.Put, $"/stages/{key}", new { done, date, startDate, note });

    public async Task<JsonElement> GetAsync()
    {
        var response = await client.GetAsync(U($"/api/v1/purchases/{Id}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ETag = response.Headers.ETag!;
        return await response.JsonAsync();
    }
}
