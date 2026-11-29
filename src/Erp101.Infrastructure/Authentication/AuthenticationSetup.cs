using Microsoft.Extensions.Hosting;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Erp101.Infrastructure.Authentication;

internal static class AuthenticationSetup
{
    public static IServiceCollection AddEmployeeAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Section))
            .ValidateDataAnnotations()
            .Validate<IHostEnvironment>(
                (jwt, environment) => environment.IsDevelopment() || !JwtOptions.IsPublished(jwt.SigningKey),
                "Jwt:SigningKey is a published example value. Set a random secret of at least 32 characters.")
            .ValidateOnStart();

        // Employee is the Identity user; no Identity roles (our Role carries the permissions).
        services.AddIdentityCore<Employee>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<ITokenService, TokenService>();
        services.AddOptions<LockoutOptions>().Bind(configuration.GetSection(LockoutOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<ILoginThrottle, RedisLoginThrottle>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false; // keep "sub", "email"… as they are
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = TokenService.SigningKey(jwt.Value),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = RejectStaleSessionsAsync,
                    OnMessageReceived = TakeHubTokenFromQuery,
                };
            });

        services.AddAuthorization(options => options.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PasswordChangedRequirement())
            .Build());
        services.AddScoped<IAuthorizationHandler, PasswordChangedHandler>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        return services;
    }

    /// <summary>
    /// Spec 09, L1: browsers cannot set headers on a WebSocket, so the live hub (<c>/hubs/live</c>) also accepts the access token as the
    /// <c>access_token</c> query string. Nothing else does.
    /// </summary>
    private static Task TakeHubTokenFromQuery(MessageReceivedContext context)
    {
        if (context.Request.Path.StartsWithSegments("/hubs/live") && context.Request.Query["access_token"] is { Count: > 0 } token)
        {
            context.Token = token;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// A valid signature is not enough: the employee must still exist and be active (R10), and the token's
    /// security stamp must match (a password change or reset ends older sessions).
    /// </summary>
    private static async Task RejectStaleSessionsAsync(TokenValidatedContext context)
    {
        var accessService = context.HttpContext.RequestServices.GetRequiredService<IAccessService>();
        var access = await AccessResolver.GetAsync(context.HttpContext, accessService, context.Principal);
        var stamp = context.Principal?.FindFirst(TokenService.SecurityStampClaim)?.Value;

        if (access is null || !access.IsActive || access.SecurityStamp != stamp)
        {
            context.Fail("Session is no longer valid.");
        }
    }
}
