using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.Backups;
using Erp101.Domain.People;
using Erp101.Infrastructure.Backups;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Backups.BackupsApi;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Backups;

/// <summary>Spec 20 §8: making, listing, downloading and deleting backups (S1 to S5) and the checks before a restore (S8).</summary>
[Collection(BackupsCollection.Name)]
public sealed class BackupsTests(BackupApiFactory factory)
{
    [Fact]
    public async Task S1_a_backup_starts_running_then_is_ready_and_holds_the_manifest_a_readable_dump_and_every_uploaded_file()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var bytes = Bytes(5000, 3);
        var (fileId, _, _) = await UploadedAsync(admin, "bom-node", root, "plan.pdf", bytes);
        var key = await KeyOfAsync(fileId);

        var response = await admin.PostAsync(U(BasePath), null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var created = await response.JsonAsync();
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal("running", created.GetProperty("status").GetString());
        Assert.Equal("manual", created.GetProperty("kind").GetString());
        Assert.Matches(@"^erp101-\d{8}-\d{6}$", created.GetProperty("name").GetString());
        Assert.False(string.IsNullOrEmpty(created.GetProperty("createdBy").GetProperty("name").GetString()));

        var done = await WaitUntilDoneAsync(admin, id);

        Assert.Equal("ready", done.GetProperty("status").GetString());
        Assert.False(done.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null);
        Assert.True(done.GetProperty("databaseBytes").GetInt64() > 0);
        Assert.True(done.GetProperty("fileCount").GetInt32() >= 1);
        Assert.True(done.GetProperty("fileBytes").GetInt64() >= bytes.Length);
        Assert.Equal(done.GetProperty("databaseBytes").GetInt64() + done.GetProperty("fileBytes").GetInt64(), done.GetProperty("totalBytes").GetInt64());
        Assert.False(string.IsNullOrEmpty(done.GetProperty("lastMigration").GetString()));
        Assert.True(done.TryGetProperty("finishedAt", out var finished) && finished.ValueKind == JsonValueKind.String);

        // Two files beside each other, no leftovers.
        Assert.True(File.Exists(ArchivePath(factory, done)));
        Assert.True(File.Exists(ManifestPath(factory, done)));
        Assert.Empty(Directory.GetFiles(factory.BackupsDirectory, "*.part"));
        Assert.Empty(Directory.GetFiles(factory.BackupsDirectory, "*.tmp"));

        var entries = await ReadArchiveAsync(ArchivePath(factory, done));
        Assert.Contains("manifest.json", entries.Keys);
        Assert.Equal(bytes, entries["files/" + key]);
        Assert.Equal(done.GetProperty("fileCount").GetInt32(), entries.Keys.Count(k => k.StartsWith("files/", StringComparison.Ordinal)));
        var manifestInside = JsonSerializer.Deserialize<BackupManifest>(entries["manifest.json"], BackupStore.Json)!;
        Assert.Equal(id, manifestInside.Id);

        var dump = Path.Combine(Path.GetTempPath(), $"erp101-s1-{Guid.NewGuid():N}.dump");
        try
        {
            await File.WriteAllBytesAsync(dump, entries["database.dump"]);
            var (code, output) = await RunPgToolAsync("pg_restore", "--list", dump);
            Assert.True(code == 0, output);
            Assert.Contains("people", output, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(dump);
        }

        var list = await (await admin.GetAsync(U(BasePath))).JsonAsync();
        Assert.Contains(list.GetProperty("items").EnumerateArray(), m => m.GetProperty("id").GetGuid() == id);
        Assert.True(list.GetProperty("freeBytes").GetInt64() > 0);
        Assert.Equal(JsonValueKind.Null, list.GetProperty("busy").ValueKind);

        // B14: created is in the audit log.
        Assert.Contains(await AuditRowsAsync(id), r => r.Action == AuditAction.Insert && r.After!.Contains("\"created\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task S2_a_user_with_every_catalog_permission_but_not_the_administrator_role_is_refused_everywhere()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var id = ready.GetProperty("id").GetGuid();
        var before = (await (await admin.GetAsync(U(BasePath))).JsonAsync()).GetProperty("items").GetArrayLength();
        using var other = await PersonAsync(factory, admin, [.. Permissions.All]);

        var attempts = new (HttpMethod Method, string Path, object? Body)[]
        {
            (HttpMethod.Get, BasePath, null),
            (HttpMethod.Post, BasePath, null),
            (HttpMethod.Get, $"{BasePath}/{id}", null),
            (HttpMethod.Post, $"{BasePath}/{id}/download-link", null),
            (HttpMethod.Delete, $"{BasePath}/{id}", null),
            (HttpMethod.Post, $"{BasePath}/{id}/restore", new { confirmName = ready.GetProperty("name").GetString() }),
        };

        foreach (var (method, path, body) in attempts)
        {
            var response = await SendAsync(other.Client, method, path, null, body);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {path} → {(int)response.StatusCode}");
            Assert.Equal("Backup.AdministratorOnly", await response.ProblemCodeAsync());
        }

        // Nothing happened, and without signing in it is 401.
        Assert.Equal(before, (await (await admin.GetAsync(U(BasePath))).JsonAsync()).GetProperty("items").GetArrayLength());
        Assert.Equal("ready", (await GetAsync(admin, id)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(U(BasePath))).StatusCode);
    }

    [Fact]
    public async Task S3_a_second_backup_while_one_runs_is_refused_as_busy()
    {
        using var admin = await factory.AdminClientAsync();
        var gate = factory.Services.GetRequiredService<BackupLock>();
        var held = Guid.NewGuid();
        await using var lease = await gate.TryAcquireAsync(new BackupLock.Holder("backup", held, DateTimeOffset.UtcNow, null));
        Assert.NotNull(lease);

        var refused = await admin.PostAsync(U(BasePath), null);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Backup.Busy", await refused.ProblemCodeAsync());
        var busy = (await (await admin.GetAsync(U(BasePath))).JsonAsync()).GetProperty("busy");
        Assert.Equal("backup", busy.GetProperty("operation").GetString());
        Assert.Equal(held, busy.GetProperty("backupId").GetGuid());
    }

    [Fact]
    public async Task S3_two_requests_at_once_start_one_backup_and_the_lock_is_free_again_afterwards()
    {
        using var admin = await factory.AdminClientAsync();
        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => admin.PostAsync(U(BasePath), null)));

        var accepted = responses.Where(r => r.StatusCode == HttpStatusCode.Accepted).ToList();
        Assert.NotEmpty(accepted);
        Assert.All(responses.Except(accepted), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        foreach (var response in accepted)
        {
            await WaitUntilDoneAsync(admin, (await response.JsonAsync()).GetProperty("id").GetGuid());
        }

        await CreateReadyAsync(admin);
    }

    [Fact]
    public async Task S11_the_system_makes_a_scheduled_backup_when_due_and_keeps_only_the_newest_backups_on_the_server()
    {
        using var admin = await factory.AdminClientAsync();
        var manual = await CreateReadyAsync(admin);
        var scheduler = factory.Services.GetRequiredService<BackupScheduler>();
        var store = StoreOf(factory);
        async Task<List<BackupManifest>> ScheduledAsync() => [.. (await store.ListAsync(CancellationToken.None)).Where(m => m.Kind == BackupKind.Scheduled)];

        // B16: due (none yet) → one scheduled backup of the database and every file, by the system.
        await scheduler.TickAsync(TimeSpan.FromHours(12), 14, CancellationToken.None);
        var made = Assert.Single(await ScheduledAsync());
        var done = await WaitUntilDoneAsync(admin, made.Id);
        Assert.Equal("ready", done.GetProperty("status").GetString());
        Assert.Equal("scheduled", done.GetProperty("kind").GetString());
        Assert.Equal("النظام", done.GetProperty("createdBy").GetProperty("name").GetString());
        var entries = await ReadArchiveAsync(ArchivePath(factory, done));
        Assert.Contains("database.dump", entries.Keys);
        Assert.Equal(done.GetProperty("fileCount").GetInt32(), entries.Keys.Count(k => k.StartsWith("files/", StringComparison.Ordinal)));

        // Not due again within the interval.
        await scheduler.TickAsync(TimeSpan.FromHours(12), 14, CancellationToken.None);
        Assert.Single(await ScheduledAsync());

        // B17: the server keeps the newest ready backups of any kind; the older manual one goes (files and all, audited).
        await scheduler.TickAsync(TimeSpan.FromHours(12), 1, CancellationToken.None);
        var left = await store.ListAsync(CancellationToken.None);
        Assert.Equal(made.Id, Assert.Single(left, m => m.IsReady).Id);
        Assert.False(File.Exists(ArchivePath(factory, manual)));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"{BasePath}/{manual.GetProperty("id").GetGuid()}"))).StatusCode);
        Assert.Contains(await AuditRowsAsync(manual.GetProperty("id").GetGuid()), r => r.Action == AuditAction.Delete);

        // B16: the administrator deletes the scheduled backup; the next look does not make a new one before the interval: its start is remembered.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(U($"{BasePath}/{made.Id}"))).StatusCode);
        Assert.Equal(made.CreatedAt, await store.LastScheduledAsync(CancellationToken.None));
        await scheduler.TickAsync(TimeSpan.FromHours(12), 3, CancellationToken.None);
        Assert.Empty(await ScheduledAsync());
    }

    [Fact]
    public async Task S4_a_download_link_works_once_then_is_gone_and_an_expired_one_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var id = ready.GetProperty("id").GetGuid();
        using var anonymous = factory.CreateClient();

        var issued = await admin.PostAsync(U($"{BasePath}/{id}/download-link"), null);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        var link = await issued.JsonAsync();
        var url = link.GetProperty("url").GetString()!;
        Assert.StartsWith("/api/v1/system/backups/download?token=", url, StringComparison.Ordinal);
        Assert.True(link.GetProperty("expiresAt").GetDateTimeOffset() > DateTimeOffset.UtcNow);

        // The token is the proof: no sign-in header.
        var first = await anonymous.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("application/x-tar", first.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", first.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(ready.GetProperty("name").GetString() + ".tar", first.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        Assert.Equal(await File.ReadAllBytesAsync(ArchivePath(factory, ready)), await first.Content.ReadAsByteArrayAsync());

        var second = await anonymous.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal("Backup.LinkInvalid", await second.ProblemCodeAsync());

        var expired = await (await admin.PostAsync(U($"{BasePath}/{id}/download-link"), null)).JsonAsync();
        await Task.Delay(TimeSpan.FromSeconds(4));
        Assert.Equal("Backup.LinkInvalid", await (await anonymous.GetAsync(U(expired.GetProperty("url").GetString()!))).ProblemCodeAsync());
        Assert.Equal("Backup.LinkInvalid", await (await anonymous.GetAsync(U($"{BasePath}/download?token=not-a-token"))).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(U($"{BasePath}/download"))).StatusCode);

        Assert.Contains(await AuditRowsAsync(id), r => r.After!.Contains("\"downloaded\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task S4_a_link_races_to_one_download_only_and_a_running_backup_has_no_link()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var link = await (await admin.PostAsync(U($"{BasePath}/{ready.GetProperty("id").GetGuid()}/download-link"), null)).JsonAsync();
        using var anonymous = factory.CreateClient();

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => anonymous.GetAsync(U(link.GetProperty("url").GetString()!))));

        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
        Assert.All(answers.Where(a => a.StatusCode != HttpStatusCode.OK), a => Assert.Equal(HttpStatusCode.NotFound, a.StatusCode));

        var running = await WriteRunningManifestAsync(factory);
        try
        {
            var refused = await admin.PostAsync(U($"{BasePath}/{running.Id}/download-link"), null);
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            Assert.Equal("Backup.NotReady", await refused.ProblemCodeAsync());
        }
        finally
        {
            StoreOf(factory).Delete(running.Name);
        }
    }

    [Fact]
    public async Task S5_deleting_a_ready_backup_removes_both_files_and_a_running_one_cannot_be_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var id = ready.GetProperty("id").GetGuid();
        var running = await WriteRunningManifestAsync(factory);

        var refused = await admin.DeleteAsync(U($"{BasePath}/{running.Id}"));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Backup.Running", await refused.ProblemCodeAsync());
        Assert.True(File.Exists(StoreOf(factory).ManifestPath(running.Name)));
        StoreOf(factory).Delete(running.Name);

        var deleted = await admin.DeleteAsync(U($"{BasePath}/{id}"));

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(File.Exists(ArchivePath(factory, ready)));
        Assert.False(File.Exists(ManifestPath(factory, ready)));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"{BasePath}/{id}"))).StatusCode);
        Assert.Equal("Backup.NotFound", await (await admin.DeleteAsync(U($"{BasePath}/{id}"))).ProblemCodeAsync());
        Assert.Contains(await AuditRowsAsync(id), r => r.Action == AuditAction.Delete);
    }

    [Fact]
    public async Task S8_a_wrong_confirmation_name_is_refused_and_nothing_starts()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var id = ready.GetProperty("id").GetGuid();
        var before = (await (await admin.GetAsync(U(BasePath))).JsonAsync()).GetProperty("items").GetArrayLength();

        foreach (var wrong in new[] { "wrong", string.Empty, "ERP101-20000101-000000" })
        {
            var refused = await RestoreAsync(admin, id, wrong);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("Backup.ConfirmationMismatch", await refused.ProblemCodeAsync());
        }

        var after = await (await admin.GetAsync(U(BasePath))).JsonAsync();
        Assert.Equal(before, after.GetProperty("items").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, after.GetProperty("busy").ValueKind);
    }

    [Fact]
    public async Task S8_a_backup_with_an_unknown_last_migration_and_one_not_ready_cannot_be_restored()
    {
        using var admin = await factory.AdminClientAsync();
        var ready = await CreateReadyAsync(admin);
        var id = ready.GetProperty("id").GetGuid();
        var name = ready.GetProperty("name").GetString()!;

        // Made by a newer version: the manifest names a migration this code does not have.
        var store = StoreOf(factory);
        var manifest = (await store.FindAsync(id, CancellationToken.None))!;
        await store.SaveAsync(manifest with { LastMigration = "29990101000000_FromTheFuture" }, CancellationToken.None);

        var refused = await RestoreAsync(admin, id, name);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Backup.NewerVersion", await refused.ProblemCodeAsync());
        Assert.Equal(JsonValueKind.Null, (await (await admin.GetAsync(U(BasePath))).JsonAsync()).GetProperty("busy").ValueKind);

        var running = await WriteRunningManifestAsync(factory);
        try
        {
            var notReady = await RestoreAsync(admin, running.Id, running.Name);
            Assert.Equal(HttpStatusCode.Conflict, notReady.StatusCode);
            Assert.Equal("Backup.NotReady", await notReady.ProblemCodeAsync());
        }
        finally
        {
            store.Delete(running.Name);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await RestoreAsync(admin, Guid.NewGuid(), name)).StatusCode);
    }

    [Fact]
    public async Task A_running_manifest_left_by_a_stopped_process_is_marked_failed_at_start()
    {
        // The recovery the worker runs at start; calling it again is what a restarted process does.
        var left = await WriteRunningManifestAsync(factory);
        var partial = Path.Combine(factory.BackupsDirectory, left.Name + ".tar.part");
        await File.WriteAllTextAsync(partial, "half");
        try
        {
            await factory.Services.GetRequiredService<BackupRecovery>().RecoverAsync();
            var now = (await StoreOf(factory).FindAsync(left.Id, CancellationToken.None))!;

            Assert.Equal(BackupStatus.Failed, now.Status);
            Assert.False(string.IsNullOrEmpty(now.Error));
            Assert.False(File.Exists(partial));
        }
        finally
        {
            StoreOf(factory).Delete(left.Name);
        }
    }

    private async Task<string> KeyOfAsync(Guid attachmentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Attachments.AsNoTracking().Where(a => a.Id == attachmentId).Select(a => a.StorageKey).SingleAsync();
    }

    private async Task<List<AuditLogEntry>> AuditRowsAsync(Guid backupId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Set<AuditLogEntry>().AsNoTracking().Where(e => e.Entity == "system.backups" && e.EntityId == backupId).OrderBy(e => e.At).ToListAsync();
    }
}
