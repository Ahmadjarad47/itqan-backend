using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// Only the upload endpoints accept large bodies. Everything else, anonymous sign-in included, is held to a small JSON size, so
/// nobody can make the server buffer and parse tens of megabytes.
/// </summary>
internal static class BodyLimitMiddleware
{
    public const long DefaultMaxBytes = 1024 * 1024;

    public static IApplicationBuilder UseBodyLimits(this IApplicationBuilder app, long defaultMaxBytes) =>
        app.Use(async (context, next) =>
        {
            var limit = context.GetEndpoint()?.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize ?? defaultMaxBytes;
            if (context.Request.ContentLength > limit)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                await context.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status413PayloadTooLarge,
                        Title = "حجم الطلب أكبر من المسموح.",
                        Extensions = { ["code"] = "Request.TooLarge" },
                    },
                    options: null,
                    contentType: "application/problem+json");
                return;
            }

            // A body without a length (chunked) is stopped by the server while it is read.
            if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
            {
                feature.MaxRequestBodySize = limit;
            }

            await next(context);
        });
}
