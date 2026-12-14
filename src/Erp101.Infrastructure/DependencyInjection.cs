using System.Data.Common;
using Erp101.Application.Abstractions.Auditing;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Office;
using Erp101.Application.Abstractions.Reports;
using Erp101.Application.Abstractions.Storage;
using Erp101.Infrastructure.Authentication;
using Erp101.Infrastructure.Caching;
using Erp101.Infrastructure.Events;
using Erp101.Infrastructure.Office;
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
        services.AddSingleton<Erp101.Application.Abstractions.Idempotency.IIdempotencyStore, RedisIdempotencyStore>();
        services.AddSingleton<LiveConnections>();
        services.AddSingleton<IAccessChangeNotifier>(sp => sp.GetRequiredService<LiveConnections>());
        services.AddSingleton<InFlightRequests>();
        services.AddSingleton<IVersionedCache, VersionedCache>();

        // Spec 09: file bytes in MinIO (S3 API), and the live hub whose signals reach every API instance through Redis.
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.Section));
        services.AddSingleton<IFileStorage, S3FileStorage>();
        services.AddSingleton<IBranchReportWorkbook, Reports.BranchReportWorkbook>();
        services.AddSingleton(new FileLimits { MaxBytes = configuration.GetValue("Files:MaxBytes", Domain.Files.AttachmentRules.DefaultMaxBytes) });
        AddFilePreviewAndOffice(services, configuration);
        AddBackups(services, configuration);

        services.AddSignalR().AddStackExchangeRedis(cache, options => options.Configuration.ChannelPrefix = RedisChannel.Literal("erp101:live"));

        services.AddHealthChecks()
            .AddNpgSql(database, name: "postgresql")
            .AddRedis(cache, name: "redis");

        return services;
    }

    /// <summary>Spec 20: backups kept in a folder, made with pg_dump, restored from the admin screen; the one background worker that runs them.</summary>
    private static void AddBackups(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<Backups.BackupOptions>(configuration.GetSection(Backups.BackupOptions.Section));
        services.AddSingleton<Backups.BackupStore>();
        services.AddSingleton<Backups.PostgresTools>();
        services.AddSingleton<Backups.BackupLock>();
        services.AddSingleton<Backups.MaintenanceState>();
        services.AddSingleton<IMaintenanceState>(sp => sp.GetRequiredService<Backups.MaintenanceState>());
        services.AddSingleton<Backups.DownloadLinks>();
        services.AddSingleton<Backups.BackupAudit>();
        services.AddSingleton<Backups.BackupRecovery>();
        services.AddSingleton<Backups.BackupQueue>();
        services.AddSingleton<Backups.BackupRunner>();
        services.AddSingleton<Backups.RestoreRunner>();
        services.AddSingleton<Backups.BackupService>();
        services.AddSingleton<IBackupService>(sp => sp.GetRequiredService<Backups.BackupService>());
        services.AddHostedService<Backups.BackupWorker>();
        services.AddSingleton(sp => new Backups.BackupScheduler( // B16, B17
            sp.GetRequiredService<Backups.BackupService>(),
            sp.GetRequiredService<Backups.BackupStore>(),
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<Backups.BackupOptions>>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Backups.BackupScheduler>>()));
        services.AddHostedService(sp => sp.GetRequiredService<Backups.BackupScheduler>());
    }

    /// <summary>Spec 18: the DWG to DXF worker (V1) and the OnlyOffice integration (O1 to O3, validated at start when enabled).</summary>
    private static void AddFilePreviewAndOffice(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DwgOptions>(configuration.GetSection(DwgOptions.Section));
        services.AddSingleton<IDwgConverter, LibreDwgConverter>();
        services.AddScoped<DwgPreviewProcessor>();
        if (configuration.GetValue(DwgOptions.Section + ":" + nameof(DwgOptions.DwgPreviewEnabled), true))
        {
            services.AddHostedService<DwgPreviewWorker>();
        }

        var office = configuration.GetSection(OfficeSettings.Section).Get<OfficeSettings>() ?? new OfficeSettings();
        if (office.Enabled)
        {
            // A wrong value is found at start, not when the first user opens a file.
            if (office.JwtSecret.Length < 32)
            {
                throw new InvalidOperationException("OnlyOffice:JwtSecret must be at least 32 characters when OnlyOffice:Enabled is true.");
            }

            foreach (var (name, value) in new[] { ("DocServerInternalUrl", office.DocServerInternalUrl), ("ApiInternalUrl", office.ApiInternalUrl) })
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
                {
                    throw new InvalidOperationException($"OnlyOffice:{name} must be an absolute http(s) URL when OnlyOffice:Enabled is true.");
                }
            }

            if (office.DocServerPublicUrl.Length > 0 && !Uri.TryCreate(office.DocServerPublicUrl, UriKind.Absolute, out _))
            {
                throw new InvalidOperationException("OnlyOffice:DocServerPublicUrl must be an absolute URL.");
            }

            if (!office.PublicPath.StartsWith('/'))
            {
                throw new InvalidOperationException("OnlyOffice:PublicPath must start with '/'.");
            }
        }

        services.AddSingleton(office);
        services.AddSingleton<IOfficeTokens, OfficeTokens>();
        services.AddHttpClient(OfficeDocumentDownloader.ClientName, client => client.Timeout = TimeSpan.FromMinutes(2))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }); // a redirect could leave the document server's address
        services.AddSingleton<IOfficeDocumentDownloader, OfficeDocumentDownloader>();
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
        services.AddScoped<IAuditLogReader, AuditLogReader>();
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
        await StandardStationsSeeder.SeedAsync(services, configuration);
    }

    /// <summary>Applies pending EF Core migrations. Used at startup in development and docker-compose.</summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
    }
}
