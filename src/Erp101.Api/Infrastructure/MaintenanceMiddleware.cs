using Erp101.Domain.Backups;
using Erp101.Infrastructure.Backups;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// Spec 20, B9: while a restore runs every request but <c>GET /api/v1/system/maintenance</c> and <c>/health</c> gets 503 <c>System.Maintenance</c> with
/// <c>Retry-After</c>. A request that was let in is counted until it ends, so the restore can wait for them before it ends the database
/// sessions. Live hub connections are not counted (they are closed when the restore starts).
/// </summary>
internal sealed class MaintenanceMiddleware(RequestDelegate next)
{
    private const int RetryAfterSeconds = 5;

    public async Task InvokeAsync(HttpContext http, MaintenanceState state)
    {
        if (IsExempt(http.Request))
        {
            await next(http);
            return;
        }

        var counted = !http.Request.Path.StartsWithSegments("/hubs");
        if (counted)
        {
            state.RequestStarted();
        }

        try
        {
            if (await state.IsActiveAsync(http.RequestAborted))
            {
                http.Response.Headers.RetryAfter = RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
                await BackupErrors.Maintenance.ToProblem().ExecuteAsync(http);
                return;
            }

            await next(http);
        }
        finally
        {
            if (counted)
            {
                state.RequestEnded();
            }
        }
    }

    private static bool IsExempt(HttpRequest request) =>
        request.Path.StartsWithSegments("/health")
        || (HttpMethods.IsGet(request.Method) && request.Path.Equals("/api/v1/system/maintenance", StringComparison.OrdinalIgnoreCase));
}

internal static class MaintenanceExtensions
{
    public static IApplicationBuilder UseMaintenance(this IApplicationBuilder app) => app.UseMiddleware<MaintenanceMiddleware>();
}
