using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Tasks;

/// <summary>One task under test: keeps its current ETag, so each change is sent with the version the last one returned. Any client may act on it.</summary>
internal sealed class TaskFlow(Guid id, EntityTagHeaderValue etag)
{
    public Guid Id { get; } = id;

    public EntityTagHeaderValue ETag { get; private set; } = etag;

    /// <summary>Sends to <c>/api/v1/tasks/{id}{suffix}</c> as <paramref name="who"/> with the current ETag; keeps the new ETag when it succeeds.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpClient who, HttpMethod method, string suffix, object? body = null)
    {
        var response = await SendAsync(who, method, suffix, ETag, body);
        if (response.IsSuccessStatusCode && response.Headers.ETag is { } next)
        {
            ETag = next;
        }

        return response;
    }

    /// <summary>Sends with an explicit ETag (or none); never updates the kept one.</summary>
    public Task<HttpResponseMessage> SendAsync(HttpClient who, HttpMethod method, string suffix, EntityTagHeaderValue? etag, object? body = null) =>
        Erp101.IntegrationTests.Organization.OrganizationApi.SendAsync(who, method, $"/api/v1/tasks/{Id}{suffix}", etag, body);

    /// <summary>Expects success and returns the body.</summary>
    public async Task<JsonElement> OkAsync(HttpClient who, HttpMethod method, string suffix, object? body = null)
    {
        var response = await SendAsync(who, method, suffix, body);
        Assert.True(response.IsSuccessStatusCode, $"{method} {suffix} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }

    public Task<HttpResponseMessage> AcceptAsync(HttpClient who) => SendAsync(who, HttpMethod.Post, "/accept");

    public Task<HttpResponseMessage> StartAsync(HttpClient who) => SendAsync(who, HttpMethod.Post, "/start");

    public Task<HttpResponseMessage> CompleteAsync(HttpClient who) => SendAsync(who, HttpMethod.Post, "/complete");

    public Task<HttpResponseMessage> ProgressAsync(HttpClient who, decimal quantity, bool ok = true, string note = "") =>
        SendAsync(who, HttpMethod.Post, "/progress", new { completedQuantity = quantity, qualityOk = ok, note });

    public Task<HttpResponseMessage> ReturnAsync(HttpClient who, string reason, string? note = null) =>
        SendAsync(who, HttpMethod.Post, "/return", new { reason, note });

    /// <summary>The task as <paramref name="who"/> sees it; refreshes the kept ETag.</summary>
    public async Task<JsonElement> GetAsync(HttpClient who)
    {
        var response = await who.GetAsync(U($"/api/v1/tasks/{Id}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ETag = response.Headers.ETag!;
        return await response.JsonAsync();
    }

    public async Task<HttpResponseMessage> PostMessageAsync(HttpClient who, string text) =>
        await who.PostAsJsonAsync(U($"/api/v1/tasks/{Id}/messages"), new { text });

    public async Task<JsonElement> MessagesAsync(HttpClient who) => await (await who.GetAsync(U($"/api/v1/tasks/{Id}/messages"))).JsonAsync();

    public async Task<HttpResponseMessage> MarkChatReadAsync(HttpClient who) => await who.PostAsync(U($"/api/v1/tasks/{Id}/messages/read"), null);
}
