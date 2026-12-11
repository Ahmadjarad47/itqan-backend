using System.Security.Cryptography;
using System.Text;
using Erp101.Application.Abstractions.Idempotency;
using Microsoft.AspNetCore.Mvc;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// The <c>Idempotency-Key</c> header on a POST of a signed-in employee: the first request with the key runs, and the same request sent
/// again (a double click, a retry after the answer was lost on the network) gets the first answer back instead of creating a second
/// record. The key is the employee's own (another employee's key never touches theirs); the request is compared by method, path,
/// If-Match and body. Only successful answers are kept (24 h): after a refusal or an error the key is free and a retry runs again.
/// Without the header nothing changes. Sign-in and file uploads are left out.
/// </summary>
internal sealed class IdempotencyMiddleware(RequestDelegate next)
{
    public const string Header = "Idempotency-Key";
    public const string ReplayedHeader = "Idempotent-Replayed";
    private const int MaxKeyLength = 100;
    private const int MaxKeptBody = 1024 * 1024;
    private static readonly TimeSpan ClaimFor = TimeSpan.FromMinutes(2); // a request that dies mid-way frees its key by then
    private static readonly TimeSpan KeepFor = TimeSpan.FromHours(24);

    public async Task InvokeAsync(HttpContext http, IIdempotencyStore store)
    {
        var request = http.Request;
        var user = http.User.FindFirst("sub")?.Value;
        if (!HttpMethods.IsPost(request.Method) || user is null || !request.Headers.TryGetValue(Header, out var values)
            || !request.Path.StartsWithSegments("/api/v1") || request.Path.StartsWithSegments("/api/v1/auth") || request.HasFormContentType)
        {
            await next(http);
            return;
        }

        var key = values.ToString().Trim();
        if (key.Length is 0 or > MaxKeyLength || key.Any(char.IsControl))
        {
            await ProblemAsync(http, StatusCodes.Status400BadRequest, "Idempotency.InvalidKey", $"قيمة {Header} يجب أن تكون نصاً من 1 إلى {MaxKeyLength} حرفاً.");
            return;
        }

        request.EnableBuffering();
        using var bodyCopy = new MemoryStream();
        await request.Body.CopyToAsync(bodyCopy, http.RequestAborted);
        request.Body.Position = 0;

        var storeKey = $"idem:{user}:{Hash(Encoding.UTF8.GetBytes(key))}";
        var fingerprint = Hash(Encoding.UTF8.GetBytes($"{request.Method} {request.Path}{request.QueryString} {request.Headers.IfMatch}\n").Concat(bodyCopy.ToArray()).ToArray());
        var begin = await store.BeginAsync(storeKey, fingerprint, ClaimFor, http.RequestAborted);
        switch (begin.State)
        {
            case IdempotencyState.InProgress:
                http.Response.Headers.RetryAfter = "1";
                await ProblemAsync(http, StatusCodes.Status409Conflict, "Idempotency.InProgress", "الطلب نفسه ما زال قيد التنفيذ. انتظر لحظة ثم أعد المحاولة.");
                return;
            case IdempotencyState.Mismatch:
                await ProblemAsync(http, StatusCodes.Status422UnprocessableEntity, "Idempotency.KeyReused", $"{Header} هذا استُخدم من قبل لطلب مختلف. أرسل مفتاحاً جديداً لكل طلب.");
                return;
            case IdempotencyState.Completed:
                await ReplayAsync(http, begin.Response!);
                return;
        }

        var original = http.Response.Body;
        using var buffer = new MemoryStream();
        http.Response.Body = buffer;
        try
        {
            await next(http);
        }
        catch
        {
            await store.AbandonAsync(storeKey, CancellationToken.None);
            throw;
        }
        finally
        {
            http.Response.Body = original;
        }

        var status = http.Response.StatusCode;
        if (status is >= 200 and < 300 && buffer.Length <= MaxKeptBody)
        {
            var response = http.Response;
            await store.CompleteAsync(storeKey, fingerprint,
                new StoredResponse(status, response.ContentType, response.Headers.Location.ToString(), response.Headers.ETag.ToString(), buffer.ToArray()), KeepFor, CancellationToken.None);
        }
        else
        {
            await store.AbandonAsync(storeKey, CancellationToken.None);
        }

        buffer.Position = 0;
        await buffer.CopyToAsync(original, http.RequestAborted);
    }

    private static async Task ReplayAsync(HttpContext http, StoredResponse stored)
    {
        var response = http.Response;
        response.StatusCode = stored.StatusCode;
        if (!string.IsNullOrEmpty(stored.ContentType)) response.ContentType = stored.ContentType;
        if (!string.IsNullOrEmpty(stored.Location)) response.Headers.Location = stored.Location;
        if (!string.IsNullOrEmpty(stored.ETag)) response.Headers.ETag = stored.ETag;
        response.Headers[ReplayedHeader] = "true";
        await response.Body.WriteAsync(stored.Body, http.RequestAborted);
    }

    private static Task ProblemAsync(HttpContext http, int status, string code, string detail)
    {
        http.Response.StatusCode = status;
        return http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = status, Detail = detail, Extensions = { ["code"] = code } },
        }).AsTask();
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}

internal static class IdempotencyExtensions
{
    public static IApplicationBuilder UseIdempotency(this IApplicationBuilder app) => app.UseMiddleware<IdempotencyMiddleware>();
}
