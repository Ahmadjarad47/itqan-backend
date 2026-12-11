using System.Diagnostics;
using Serilog;
using Serilog.Events;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// One log line per request, written OUTSIDE the exception handler so it records the status the client really got: placed inside, it
/// saw the exception first and logged a 500 with a stack trace for every 409/412 the handler then answered (362 "500" lines for 6
/// real 500s in the load test). Each line names the employee, the client address and the trace id, so a line can be followed up later
/// (the trace id is also in every problem+json the client receives).
/// </summary>
internal static class RequestLogging
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms (user {UserId}, ip {ClientIp}, trace {TraceId})";
            options.GetLevel = (http, _, exception) =>
                exception is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error
                // Conflicts, stale versions, rule refusals and rate limits: worth seeing when something goes wrong, not errors.
                : http.Response.StatusCode is 409 or 412 or 422 or 429 ? LogEventLevel.Warning
                : LogEventLevel.Information;
            options.EnrichDiagnosticContext = (context, http) =>
            {
                context.Set("UserId", http.User.FindFirst("sub")?.Value ?? "-");
                context.Set("ClientIp", http.Connection.RemoteIpAddress?.ToString() ?? "-");
                context.Set("TraceId", Activity.Current?.Id ?? http.TraceIdentifier);
            };
        });
}
