using System.Diagnostics;
using System.Formats.Tar;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.Backups;
using Erp101.Infrastructure.Backups;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Backups;

/// <summary>Helpers over the part 20 endpoints.</summary>
internal static class BackupsApi
{
    public const string BasePath = "/api/v1/system/backups";

    public static async Task<JsonElement> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsync(U(BasePath), null);
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, $"create backup → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }

    public static async Task<JsonElement> GetAsync(HttpClient client, Guid id)
    {
        var response = await client.GetAsync(U($"{BasePath}/{id}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    /// <summary>Polls the manifest until it is not running any more.</summary>
    public static async Task<JsonElement> WaitUntilDoneAsync(HttpClient client, Guid id, int seconds = 120)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until)
        {
            var manifest = await GetAsync(client, id);
            if (manifest.GetProperty("status").GetString() != "running")
            {
                return manifest;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Backup {id} was still running after {seconds} s.");
    }

    public static async Task<JsonElement> CreateReadyAsync(HttpClient client)
    {
        var created = await CreateAsync(client);
        var done = await WaitUntilDoneAsync(client, created.GetProperty("id").GetGuid());
        Assert.True(done.GetProperty("status").GetString() == "ready", $"the backup did not become ready: {done}");
        return done;
    }

    /// <summary>Waits for the end of the restore that started after <paramref name="since"/>, through the anonymous status endpoint.</summary>
    public static async Task<JsonElement> WaitForRestoreAsync(HttpClient anonymous, DateTimeOffset since, int seconds = 180)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until)
        {
            var status = await (await anonymous.GetAsync(U("/api/v1/system/maintenance"))).JsonAsync();
            if (!status.GetProperty("active").GetBoolean()
                && status.TryGetProperty("outcome", out var outcome) && outcome.ValueKind == JsonValueKind.Object
                && outcome.GetProperty("finishedAt").GetDateTimeOffset() >= since)
            {
                return outcome;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException("The restore did not end.");
    }

    public static string ArchivePath(ApiFactory factory, JsonElement manifest) => Path.Combine(factory.BackupsDirectory, manifest.GetProperty("name").GetString() + ".tar");

    public static string ManifestPath(ApiFactory factory, JsonElement manifest) => Path.Combine(factory.BackupsDirectory, manifest.GetProperty("name").GetString() + ".json");

    /// <summary>Entry name to bytes of every entry of the archive.</summary>
    public static async Task<Dictionary<string, byte[]>> ReadArchiveAsync(string path)
    {
        var entries = new Dictionary<string, byte[]>();
        await using var file = File.OpenRead(path);
        await using var reader = new TarReader(file);
        while (await reader.GetNextEntryAsync() is { } entry)
        {
            using var content = new MemoryStream();
            if (entry.DataStream is { } stream)
            {
                await stream.CopyToAsync(content);
            }

            entries[entry.Name] = content.ToArray();
        }

        return entries;
    }

    /// <summary>Runs a PostgreSQL client tool of the test machine; returns its exit code and output.</summary>
    public static async Task<(int ExitCode, string Output)> RunPgToolAsync(string tool, params string[] arguments)
    {
        var directory = ApiFactory.PostgresToolsDirectory();
        var file = OperatingSystem.IsWindows() ? tool + ".exe" : tool;
        var start = new ProcessStartInfo(directory.Length == 0 ? file : Path.Combine(directory, file))
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await errors);
    }

    public static BackupStore StoreOf(ApiFactory factory) => factory.Services.GetRequiredService<BackupStore>();

    /// <summary>A manifest still running, as a process that stopped mid-way would leave it.</summary>
    public static async Task<BackupManifest> WriteRunningManifestAsync(ApiFactory factory)
    {
        var store = StoreOf(factory);
        var now = DateTimeOffset.UtcNow;
        var manifest = new BackupManifest
        {
            Id = Guid.NewGuid(),
            Name = BackupNaming.UniqueNameAt(now.AddDays(-1), store.NameTaken),
            Kind = BackupKind.Manual,
            Status = BackupStatus.Running,
            CreatedAt = now.AddDays(-1),
            CreatedBy = new BackupActor(Guid.NewGuid(), "اختبار"),
        };
        await store.SaveAsync(manifest, CancellationToken.None);
        return manifest;
    }

    public static async Task<HttpResponseMessage> RestoreAsync(HttpClient client, Guid id, string confirmName) =>
        await client.PostAsJsonAsync(U($"{BasePath}/{id}/restore"), new { confirmName });
}
