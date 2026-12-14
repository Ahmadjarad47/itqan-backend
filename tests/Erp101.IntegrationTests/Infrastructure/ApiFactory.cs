using System.Net.Http.Headers;
using System.Net.Http.Json;
using Erp101.Api.Endpoints;
using Erp101.Infrastructure;
using Erp101.Application.Abstractions.Office;
using Erp101.Application.Abstractions.Storage;
using Erp101.Infrastructure.Office;
using Erp101.IntegrationTests.Files;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Probe;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Erp101.IntegrationTests.Infrastructure;

/// <summary>
/// Starts PostgreSQL and Redis containers once per test run and hosts the real API against them,
/// seeded with the demo organization (spec 01 §7). The foundation part adds a test-only "probe" table and
/// endpoints (see <see cref="ProbeItem"/>) to exercise audit, ETag and error handling.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@factory.example";
    public const string AdminPassword = "Admin12345";
    public const string DemoPassword = "Demo12345";

    // Same images as docker-compose.yml.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("erp101_tests")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7").Build();

    // The object store of spec 09: SeaweedFS with its S3 API (same image as docker-compose.yml). MinIO's community image is no longer published.
    private const string StorageUser = "erp101-tests";
    private const string StoragePassword = "erp101-tests-secret";

    private readonly IContainer _storage = new ContainerBuilder("chrislusf/seaweedfs:4.55@sha256:7ca46aeae2f223b37e5d91593c17ab37738eec6df6ab69b48a0487f7643342b9")
        .WithCommand("server", "-s3", "-dir=/data", "-master.volumeSizeLimitMB=64", "-volume.max=20")
        .WithEnvironment("AWS_ACCESS_KEY_ID", StorageUser)
        .WithEnvironment("AWS_SECRET_ACCESS_KEY", StoragePassword)
        .WithPortBinding(8333, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(8333))
        .Build();

    /// <summary>Counts the SQL statements of a request, to guard lists against one query per row.</summary>
    public QueryCounter Queries { get; } = new();

    /// <summary>The converter every test host uses instead of dwg2dxf (the worker is off; tests call the processor).</summary>
    public FakeDwgConverter Dwg { get; } = new();

    /// <summary>The document server behind the Office callback downloads.</summary>
    public FakeDocServer DocServer { get; } = new();

    public const string OfficeSecret = "office-test-secret-0123456789-abcdefghij";

    public string StorageEndpoint => $"http://{_storage.Hostname}:{_storage.GetMappedPublicPort(8333)}";

    public string DatabaseConnectionString => _postgres.GetConnectionString();

    /// <summary>A second, empty database on the same server, for migration tests.</summary>
    public string EmptyDatabaseConnectionString =>
        new Npgsql.NpgsqlConnectionStringBuilder(DatabaseConnectionString) { Database = "erp101_migrations" }.ConnectionString;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync(), _storage.StartAsync());
        await _postgres.ExecScriptAsync("CREATE DATABASE erp101_migrations;");

        // The probe table is not part of the migrations, so the test database is created from the model.
        await using (var scope = Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;
            if (UsesMigrations)
            {
                await database.MigrateAsync();
            }
            else
            {
                await database.EnsureCreatedAsync();
            }
        }

        await Services.SeedDatabaseAsync(Services.GetRequiredService<IConfiguration>());
        await WaitForStorageAsync();
    }

    /// <summary>The store's S3 port opens before its volume server has registered; the first writes fail until it has.</summary>
    private async Task WaitForStorageAsync()
    {
        var storage = Services.GetRequiredService<Erp101.Application.Abstractions.Storage.IFileStorage>();
        const string probe = "probe/ready";
        for (var attempt = 0; attempt < 60; attempt++)
        {
            using var content = new MemoryStream([1, 2, 3]);
            if ((await storage.PutAsync(probe, content, "application/octet-stream", CancellationToken.None)).IsSuccess)
            {
                await storage.DeleteAsync(probe, CancellationToken.None);
                return;
            }

            await Task.Delay(1000);
        }

        throw new InvalidOperationException("The object store did not become ready.");
    }

    /// <summary>The backups of spec 20 restore a database, so they get one built by the migrations (with a migration history) and no probe table.</summary>
    protected virtual bool UsesMigrations => false;

    /// <summary>The folder of the archives; one per factory.</summary>
    public string BackupsDirectory { get; } = Path.Combine(Path.GetTempPath(), "erp101-tests-backups-" + Guid.NewGuid().ToString("N"));

    /// <summary>How long a download link lives in the tests.</summary>
    protected virtual int DownloadLinkSeconds => 60;

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(BackupsDirectory))
        {
            Directory.Delete(BackupsDirectory, recursive: true);
        }

        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask(), _storage.DisposeAsync().AsTask());
    }

    /// <summary>Empties the probe and audit tables so a test starts from a known state.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE test.probe_items, public.audit_log;");
    }

    /// <summary>
    /// A client signed in as the given employee (Bearer access token). Most tests create an employee and use them at once, so a
    /// pending password change is cleared first; tests of that rule sign in with LoginAsync.
    /// </summary>
    public async Task<HttpClient> SignedInClientAsync(string email, string password)
    {
        var client = CreateClient();
        var session = await SignInAsync(client, email, password);
        if (session.MustChangePassword)
        {
            await ClearPasswordChangeAsync(email);
            session = await SignInAsync(client, email, password);
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return client;
    }

    private static async Task<SessionDto> SignInAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), new { email, password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SessionDto>())!;
    }

    private async Task ClearPasswordChangeAsync(string email)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var employee = await db.Employees.SingleAsync(e => e.Email == email);
        employee.PasswordChangedByOwner();
        await db.SaveChangesAsync();
        await scope.ServiceProvider.GetRequiredService<Erp101.Application.Abstractions.Authentication.IAccessService>().InvalidateAsync(employee.Id);
    }

    public Task<HttpClient> AdminClientAsync() => SignedInClientAsync(AdminEmail, AdminPassword);

    /// <summary>
    /// The folder with pg_dump and pg_restore for the backup tests: <c>ERP101_PG_TOOLS</c>, else the newest <c>PostgreSQL\NN\bin</c> under Program Files,
    /// else empty (the tools are on the PATH). A newer client can dump and restore an older server.
    /// </summary>
    public static string PostgresToolsDirectory()
    {
        if (Environment.GetEnvironmentVariable("ERP101_PG_TOOLS") is { Length: > 0 } fromEnvironment)
        {
            return fromEnvironment;
        }

        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL");
        if (!OperatingSystem.IsWindows() || !Directory.Exists(root))
        {
            return string.Empty;
        }

        return Directory.GetDirectories(root)
            .Where(d => int.TryParse(Path.GetFileName(d), out _) && File.Exists(Path.Combine(d, "bin", "pg_dump.exe")))
            .OrderByDescending(d => int.Parse(Path.GetFileName(d), System.Globalization.CultureInfo.InvariantCulture))
            .Select(d => Path.Combine(d, "bin"))
            .FirstOrDefault() ?? string.Empty;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", DatabaseConnectionString);
        builder.UseSetting("ConnectionStrings:Cache", _redis.GetConnectionString());
        builder.UseSetting("Storage:Endpoint", StorageEndpoint);
        builder.UseSetting("Storage:AccessKey", StorageUser);
        builder.UseSetting("Storage:SecretKey", StoragePassword);
        builder.UseSetting("Storage:Bucket", "erp101-tests");
        builder.UseSetting("Backups:Directory", BackupsDirectory);
        builder.UseSetting("Backups:ToolsDirectory", PostgresToolsDirectory());
        builder.UseSetting("Backups:DownloadLinkSeconds", DownloadLinkSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("Backups:ScheduleHours", "0"); // B16 off: the scheduled-backup tests drive BackupScheduler.TickAsync themselves
        builder.UseSetting("Files:DwgPreviewEnabled", "false");
        builder.UseSetting("OnlyOffice:Enabled", "true");
        builder.UseSetting("OnlyOffice:JwtSecret", OfficeSecret);
        builder.UseSetting("OnlyOffice:DocServerInternalUrl", "http://office.test");
        builder.UseSetting("OnlyOffice:DocServerPublicUrl", "https://erp.test/office");
        builder.UseSetting("OnlyOffice:ApiInternalUrl", "http://api.test");
        builder.UseSetting("OpenApi:Enabled", "true");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Seed:OnStartup", "false");
        builder.UseSetting("Seed:Demo", "true");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoPassword", DemoPassword);
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789-abcdef");
        builder.UseSetting("RateLimiting:AuthPerMinute", "1000");
        builder.UseSetting("RateLimiting:RefreshPerMinute", "1000");
        builder.UseSetting("Auth:Lockout:PerAccount", "200"); // every test shares one client and a few seeded accounts
        builder.UseSetting("RateLimiting:HeavyPerMinute", "100000");
        builder.UseSetting("Serilog:WriteTo:1:Args:serverUrl", "http://localhost:1");

        builder.ConfigureServices(services =>
        {
            services.ConfigureDbContext<ApplicationDbContext>(options =>
            {
                if (!UsesMigrations)
                {
                    options.ReplaceService<IModelCustomizer, ProbeModelCustomizer>();
                }

                options.AddInterceptors(Queries);
            });
            if (!UsesMigrations)
            {
                services.AddTransient<IEndpoint, ProbeEndpoints>();
            }
            services.RemoveAll<IDwgConverter>();
            services.AddSingleton<IDwgConverter>(Dwg);
            services.AddHttpClient(OfficeDocumentDownloader.ClientName).ConfigurePrimaryHttpMessageHandler(() => DocServer);
        });
    }
}

public sealed record SessionDto(string AccessToken, DateTimeOffset ExpiresAt, bool MustChangePassword);

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
