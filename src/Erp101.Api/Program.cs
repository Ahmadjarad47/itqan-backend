using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Erp101.Api.Endpoints;
using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application;
using Erp101.Infrastructure;
using Erp101.Infrastructure.Realtime;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration));

// Spec 09, A2: uploads up to Files:MaxBytes (the 1 MB slack covers the multipart envelope).
var maxUploadBytes = builder.Configuration.GetValue("Files:MaxBytes", Erp101.Domain.Files.AttachmentRules.DefaultMaxBytes) + (1024 * 1024);
var maxBodyBytes = builder.Configuration.GetValue("Http:MaxBodyBytes", BodyLimitMiddleware.DefaultMaxBytes);
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = maxBodyBytes);
builder.Services.AddSingleton(new UploadLimit(maxUploadBytes));
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(form => form.MultipartBodyLengthLimit = maxUploadBytes);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

// Enums travel as kebab-case text, the same as the front end's string unions and the database (on-hold, in-production).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower, allowIntegerValues: false)));

builder.Services.AddArabicProblemDetails();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, AuthorizationResultHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "ERP101 API";
    document.Info.Description = "روابط نظام ERP101. كل جزء من النظام مجموعة مستقلة. "
        + "كل الروابط تحتاج Authorization: Bearer <accessToken> من POST /api/v1/auth/login. "
        + "قراءة سجل واحد ترجع ETag، والتعديل والحذف يطلبان If-Match بنفس القيمة.";

    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
    };
    document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
    return Task.CompletedTask;
}));
builder.Services.AddEndpoints(typeof(Program).Assembly);

// Behind a reverse proxy (Caddy in docker-compose.prod.yml) the client IP and scheme come from X-Forwarded-*.
// The proxy's address inside the Docker network is not fixed, so known proxies are cleared; this is safe only
// because the API port is not published and every request reaches it through the proxy.
var behindProxy = builder.Configuration.GetValue<bool>("ForwardedHeaders:Enabled");
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

// Spec 01 §5: brute-force protection on sign-in and refresh, per client IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    foreach (var (policy, setting, fallback) in new[]
    {
        (SessionCookie.RateLimitPolicy, "RateLimiting:AuthPerMinute", 10),
        (SessionCookie.RefreshRateLimitPolicy, "RateLimiting:RefreshPerMinute", 60),
    })
    {
        options.AddPolicy(policy, http => RateLimitPartition.GetFixedWindowLimiter(
            ClientNetwork.KeyOf(http),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue(setting, fallback),
                Window = TimeSpan.FromMinutes(1),
            }));
    }

    // Reports that replay whole stock histories: a limit per signed-in employee.
    options.AddPolicy(RateLimits.Heavy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.FindFirst("sub")?.Value ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:HeavyPerMinute", 120),
            Window = TimeSpan.FromMinutes(1),
        }));
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.ApplyMigrationsAsync();
}

if (app.Configuration.GetValue<bool>("Seed:OnStartup"))
{
    await app.Services.SeedDatabaseAsync(app.Configuration);
}

if (behindProxy)
{
    app.UseForwardedHeaders();
}

// For answers that reach a client without the reverse proxy's headers. An endpoint's own stricter policy wins.
app.Use((context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
        context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
        return Task.CompletedTask;
    });
    return next(context);
});
// Request logging wraps the exception handler, so it logs the status the client got (see RequestLogging).
app.UseRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
// Spec 20, B9: during a restore everything but the status and /health answers 503. Before sign-in, so no request touches the database.
app.UseMaintenance();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseBodyLimits(maxBodyBytes);
// After sign-in (keys are per employee) and the body limit (it reads the body): see IdempotencyMiddleware.
app.UseIdempotency();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs", options => options
        .WithTitle("ERP101 API")
        .AddPreferredSecuritySchemes("Bearer"));
}

// /health only says the process answers (it is anonymous and probed often); /health/ready also asks the database and Redis.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
// Spec 09: server-to-client "changed" signals. A connection ends when its access token does.
app.MapHub<LiveHub>("/hubs/live", hub => hub.CloseOnAuthenticationExpiration = true);

// Everything under /api/v1 needs a signed-in employee unless an endpoint says AllowAnonymous.
var api = app.MapGroup("/api/v1").RequireAuthorization();
app.MapEndpoints(api);

await app.RunAsync();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
