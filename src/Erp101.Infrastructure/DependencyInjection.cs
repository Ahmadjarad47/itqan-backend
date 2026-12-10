using System.Data.Common;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Reports;
using Erp101.Application.Abstractions.Storage;
using Erp101.Infrastructure.Authentication;
using Erp101.Infrastructure.Caching;
using Erp101.Infrastructure.Events;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.Infrastructure.Persistence.Interceptors;
using Erp101.Infrastructure.Persistence.Locking;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.Infrastructure.Realtime;
using Erp101.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StackExchange.Redis;

namespace Erp101.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var database = WithPoolLimit(
            configuration.GetConnectionString("Database")
                ?? throw new InvalidOperationException("Connection string 'Database' is not configured."),
            configuration.GetValue("Database:MaxPoolSize", DefaultMaxPoolSize));
        var cache = configuration.GetConnectionString("Cache")
            ?? throw new InvalidOperationException("Connection string 'Cache' is not configured.");

        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, UserContext>();

        AddPersistence(services, database);
        services.AddEmployeeAuthentication(configuration);

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = cache;
            options.InstanceName = "erp101:";
        });
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(cache));
        services.AddSingleton<LiveConnections>();
        services.AddSingleton<IAccessChangeNotifier>(sp => sp.GetRequiredService<LiveConnections>());
        services.AddSingleton<InFlightRequests>();
        services.AddSingleton<IVersionedCache, VersionedCache>();

        // Spec 09: file bytes in MinIO (S3 API), and the live hub whose signals reach every API instance through Redis.
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.Section));
        services.AddSingleton<IFileStorage, S3FileStorage>();
        services.AddSingleton<IBranchReportWorkbook, Reports.BranchReportWorkbook>();
        services.AddSingleton(new FileLimits { MaxBytes = configuration.GetValue("Files:MaxBytes", Domain.Files.AttachmentRules.DefaultMaxBytes) });
        services.AddSignalR().AddStackExchangeRedis(cache, options => options.Configuration.ChannelPrefix = RedisChannel.Literal("erp101:live"));

        services.AddHealthChecks()
            .AddNpgSql(database, name: "postgresql")
            .AddRedis(cache, name: "redis");

        return services;
    }

    private const int DefaultMaxPoolSize = 50;

    /// <summary>
    /// Npgsql's own pool limit (100) is more than a default PostgreSQL gives the app (100 minus the reserved slots), so under load
    /// connections get refused and retried. With a lower limit, requests wait for a free connection instead. A limit written in the
    /// connection string wins. Keep (API instances × limit) under max_connections.
    /// </summary>
    private static string WithPoolLimit(string connectionString, int maxPoolSize)
    {
        var keys = new DbConnectionStringBuilder { ConnectionString = connectionString };
        if (keys.ContainsKey("Maximum Pool Size") || keys.ContainsKey("Max Pool Size") || keys.ContainsKey("MaxPoolSize"))
        {
            return connectionString;
        }

        return new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = maxPoolSize }.ConnectionString;
    }

    private static void AddPersistence(IServiceCollection services, string connectionString)
    {
        services.AddScoped<DomainEventsDispatcher>();
        services.AddScoped<SoftDeleteInterceptor>();
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditLogInterceptor>();
        services.AddScoped<DomainEventsInterceptor>();
        services.AddScoped<AttachmentObjectsInterceptor>();
        services.AddScoped<LiveChangesInterceptor>();
        services.AddScoped<CacheInvalidationInterceptor>();

        // Interceptor order matters: stamp created/updated first, then audit (so "after" includes the stamps).
        services.AddDbContext<ApplicationDbContext>((sp, options) => options
            .UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
                npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                // Sibling collections joined into one SQL query multiply their rows (a purchase: stages × contacts × quotes).
                npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            })
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(
                sp.GetRequiredService<SoftDeleteInterceptor>(),
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<AuditLogInterceptor>(),
                sp.GetRequiredService<DomainEventsInterceptor>(),
                sp.GetRequiredService<AttachmentObjectsInterceptor>(),
                sp.GetRequiredService<CacheInvalidationInterceptor>(),
                sp.GetRequiredService<LiveChangesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IDbLocks, DbLocks>();
        services.AddScoped<INumberSequence, NumberSequence>();
    }

    /// <summary>
    /// What every installation needs (built-in roles, the administrator, the company) and, with <c>Seed:Demo</c>,
    /// demo data. One seeder per part, in dependency order.
    /// </summary>
    public static async Task SeedDatabaseAsync(this IServiceProvider services, IConfiguration configuration)
    {
        await PeopleSeeder.SeedAsync(services, configuration);
        await OrganizationSeeder.SeedAsync(services, configuration);
        await BomSeeder.SeedAsync(services, configuration);
        await ProductionSeeder.SeedAsync(services, configuration);
        await InventorySeeder.SeedAsync(services, configuration);
        await LinksSeeder.SeedAsync(services, configuration);
        await ProcurementSeeder.SeedAsync(services, configuration);
        await TasksSeeder.SeedAsync(services, configuration);
        await CustomFieldsSeeder.SeedAsync(services, configuration);
        await FileTypesSeeder.SeedAsync(services, configuration);
    }

    /// <summary>Applies pending EF Core migrations. Used at startup in development and docker-compose.</summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
    }
}
