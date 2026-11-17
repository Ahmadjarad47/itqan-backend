using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Erp101.Api.Endpoints;
using Erp101.Api.Endpoints.People.Auth.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application;
using Erp101.Infrastructure;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

// Enums travel as kebab-case text, the same as the front end's string unions and the database (on-hold, in-production).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower, allowIntegerValues: false)));

builder.Services.AddArabicProblemDetails();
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

// Spec 01 §5: brute-force protection on sign-in and refresh, per client IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(SessionCookie.RateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPerMinute", 10),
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

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi();
    app.MapScalarApiReference("/docs", options => options
        .WithTitle("ERP101 API")
        .AddPreferredSecuritySchemes("Bearer"));
}

app.MapHealthChecks("/health");

// Everything under /api/v1 needs a signed-in employee unless an endpoint says AllowAnonymous.
var api = app.MapGroup("/api/v1").RequireAuthorization();
app.MapEndpoints(api);

await app.RunAsync();

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
