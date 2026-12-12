using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// <c>pg_dump</c> and <c>pg_restore</c> as child processes (spec 20 §7). They connect with the API's own connection string; the password goes in
/// <c>PGPASSWORD</c> and never on the command line.
/// </summary>
public sealed partial class PostgresTools(IOptions<BackupOptions> options, IConfiguration configuration, ILogger<PostgresTools> logger)
{
    private const int StderrKept = 2000;
    private static readonly TimeSpan Timeout = TimeSpan.FromHours(6);

    private readonly NpgsqlConnectionStringBuilder _connection = new(configuration.GetConnectionString("Database"));
    private int? _majorVersion;

    public string DatabaseName => _connection.Database ?? string.Empty;

    /// <summary>A plain connection to the database that is not pooled: used to end the other sessions before a restore.</summary>
    public NpgsqlConnection OpenUnpooledConnection() => new(new NpgsqlConnectionStringBuilder(_connection.ConnectionString) { Pooling = false }.ConnectionString);

    /// <summary>The tools can start. Their version is read once.</summary>
    public async Task<Result> CheckAvailableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await MajorVersionAsync(cancellationToken);
            return Result.Success();
        }
        catch (BackupFailedException ex)
        {
            logger.LogError(ex, "pg_dump or pg_restore is not available");
            return BackupErrors.ToolsUnavailable;
        }
    }

    public async Task DumpAsync(string file, CancellationToken cancellationToken)
    {
        List<string> args = ["--format=custom", "--no-owner", "--no-privileges", "--file=" + file];
        if (await MajorVersionAsync(cancellationToken) >= 18)
        {
            // PostgreSQL 18's tools dump planner statistics, which a 17 server (or older) cannot load back.
            args.Add("--no-statistics");
        }

        await RunAsync("pg_dump", [.. args, .. ConnectionArgs(), "--dbname=" + DatabaseName], "pg_dump", cancellationToken);
    }

    /// <summary>B3: reads the dump back; a damaged file does not list.</summary>
    public async Task VerifyDumpAsync(string file, CancellationToken cancellationToken) =>
        await RunAsync("pg_restore", ["--list", file], "pg_restore --list", cancellationToken);

    /// <summary>
    /// B10: the database is emptied and loaded in one transaction, so any error leaves it as it was. <c>pg_restore</c> writes the dump as SQL and
    /// <c>psql --single-transaction</c> runs a preamble (drops every schema and every object of <c>public</c>, so nothing of a newer version survives)
    /// and then that SQL.
    /// </summary>
    public async Task RestoreAsync(string file, CancellationToken cancellationToken)
    {
        var preamble = file + ".preamble.sql";
        await File.WriteAllTextAsync(preamble, EmptyDatabaseSql, cancellationToken);
        try
        {
            List<string> restoreArgs = ["--no-owner", "--no-privileges"];
            if (await MajorVersionAsync(cancellationToken) >= 18)
            {
                restoreArgs.Add("--no-statistics");
            }

            using var restore = StartProcess("pg_restore", [.. restoreArgs, "--file=-", file], "pg_restore", redirectInput: false);
            using var load = StartProcess(
                "psql",
                ["-X", "-q", "-v", "ON_ERROR_STOP=1", "--single-transaction", .. ConnectionArgs(), "--dbname=" + DatabaseName, "--file=" + preamble, "--file=-"],
                "psql",
                redirectInput: true);

            var restoreFailed = false;
            var restoreErrors = new StringBuilder();
            var loadErrors = new StringBuilder();
            restore.ErrorDataReceived += (_, e) => Append(restoreErrors, e.Data);
            load.ErrorDataReceived += (_, e) => Append(loadErrors, e.Data);
            load.OutputDataReceived += (_, _) => { };
            restore.BeginErrorReadLine();
            load.BeginErrorReadLine();
            load.BeginOutputReadLine();

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(Timeout);
            try
            {
                var copy = Task.Run(
                    async () =>
                    {
                        try
                        {
                            await restore.StandardOutput.BaseStream.CopyToAsync(load.StandardInput.BaseStream, limit.Token);
                            await restore.WaitForExitAsync(limit.Token);
                            if (restore.ExitCode != 0)
                            {
                                // psql commits what it got when its input ends: a dump that stopped half-way must not be committed.
                                restoreFailed = true;
                                Kill(load);
                            }
                        }
                        catch (IOException)
                        {
                            Kill(restore); // psql stopped reading: its own exit code says why
                        }
                        finally
                        {
                            TryClose(load);
                        }
                    },
                    limit.Token);
                await Task.WhenAll(restore.WaitForExitAsync(limit.Token), load.WaitForExitAsync(limit.Token), copy);
                restore.WaitForExit();
                load.WaitForExit();
            }
            catch (OperationCanceledException)
            {
                Kill(restore);
                Kill(load);
                throw;
            }

            if (restoreFailed || (restore.ExitCode != 0 && load.ExitCode == 0))
            {
                throw Failed("pg_restore", restore.ExitCode, restoreErrors.ToString());
            }

            if (load.ExitCode != 0)
            {
                throw Failed("psql", load.ExitCode, loadErrors.ToString());
            }
        }
        finally
        {
            DeleteQuietly(preamble);
        }
    }

    private static void TryClose(Process load)
    {
        try
        {
            load.StandardInput.Close();
        }
        catch (IOException)
        {
            // already closed
        }
    }

    private BackupFailedException Failed(string label, int code, string errors)
    {
        var detail = Tail(errors);
        logger.LogError("{Label} exited with {Code}: {Detail}", label, code, detail);
        return new BackupFailedException($"فشل {label} (الرمز {code}): {detail}");
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // left in the backups folder; the next restore overwrites it
        }
    }

    /// <summary>Drops every schema but the system ones, then everything left in <c>public</c> (the migration history included). Extensions are left alone.</summary>
    private const string EmptyDatabaseSql = """
        SET client_min_messages = warning;
        DO $erp101$
        DECLARE r record;
        BEGIN
          FOR r IN SELECT nspname FROM pg_namespace
                   WHERE nspname NOT IN ('public', 'information_schema') AND nspname NOT LIKE 'pg\_%'
          LOOP
            EXECUTE format('DROP SCHEMA %I CASCADE', r.nspname);
          END LOOP;

          FOR r IN SELECT c.relname, c.relkind FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                   WHERE n.nspname = 'public' AND c.relkind IN ('r', 'p', 'f', 'v', 'm', 'S')
                     AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = c.oid AND d.deptype = 'e')
                   ORDER BY c.relkind
          LOOP
            EXECUTE format('DROP %s IF EXISTS public.%I CASCADE',
              CASE r.relkind WHEN 'v' THEN 'VIEW' WHEN 'm' THEN 'MATERIALIZED VIEW' WHEN 'S' THEN 'SEQUENCE' WHEN 'f' THEN 'FOREIGN TABLE' ELSE 'TABLE' END,
              r.relname);
          END LOOP;

          FOR r IN SELECT p.proname, pg_get_function_identity_arguments(p.oid) AS args FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
                   WHERE n.nspname = 'public' AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = p.oid AND d.deptype = 'e')
          LOOP
            EXECUTE format('DROP ROUTINE IF EXISTS public.%I(%s) CASCADE', r.proname, r.args);
          END LOOP;

          FOR r IN SELECT c.collname FROM pg_collation c JOIN pg_namespace n ON n.oid = c.collnamespace
                   WHERE n.nspname = 'public' AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = c.oid AND d.deptype = 'e')
          LOOP
            EXECUTE format('DROP COLLATION IF EXISTS public.%I CASCADE', r.collname);
          END LOOP;

          FOR r IN SELECT t.typname FROM pg_type t JOIN pg_namespace n ON n.oid = t.typnamespace
                   WHERE n.nspname = 'public' AND t.typcategory <> 'A'
                     AND (t.typtype IN ('e', 'd', 'r', 'm') OR (t.typtype = 'c' AND EXISTS (SELECT 1 FROM pg_class c WHERE c.oid = t.typrelid AND c.relkind = 'c')))
                     AND NOT EXISTS (SELECT 1 FROM pg_depend d WHERE d.objid = t.oid AND d.deptype = 'e')
          LOOP
            EXECUTE format('DROP TYPE IF EXISTS public.%I CASCADE', r.typname);
          END LOOP;
        END
        $erp101$;
        """;

    private async Task<int> MajorVersionAsync(CancellationToken cancellationToken)
    {
        if (_majorVersion is { } known)
        {
            return known;
        }

        var output = await RunAsync("pg_dump", ["--version"], "pg_dump --version", cancellationToken);
        await RunAsync("pg_restore", ["--version"], "pg_restore --version", cancellationToken);
        var match = VersionPattern().Match(output);
        _majorVersion = match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        return _majorVersion.Value;
    }

    private IEnumerable<string> ConnectionArgs()
    {
        yield return "--no-password";
        if (!string.IsNullOrEmpty(_connection.Host))
        {
            yield return "--host=" + _connection.Host.Split(',')[0].Trim();
        }

        if (_connection.Port > 0)
        {
            yield return "--port=" + _connection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrEmpty(_connection.Username))
        {
            yield return "--username=" + _connection.Username;
        }
    }

    private string ToolPath(string tool)
    {
        var file = OperatingSystem.IsWindows() ? tool + ".exe" : tool;
        var directory = options.Value.ToolsDirectory;
        return string.IsNullOrWhiteSpace(directory) ? file : Path.Combine(directory, file);
    }

    private Process StartProcess(string tool, IEnumerable<string> arguments, string label, bool redirectInput)
    {
        var start = new ProcessStartInfo(ToolPath(tool))
        {
            RedirectStandardInput = redirectInput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrEmpty(_connection.Password))
        {
            start.Environment["PGPASSWORD"] = _connection.Password;
        }

        start.Environment["PGCONNECT_TIMEOUT"] = "15";
        start.Environment["PGSSLMODE"] = _connection.SslMode switch
        {
            SslMode.Disable => "disable",
            SslMode.Allow => "allow",
            SslMode.Require => "require",
            SslMode.VerifyCA => "verify-ca",
            SslMode.VerifyFull => "verify-full",
            _ => "prefer",
        };

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new BackupFailedException($"تعذّر تشغيل {label}.");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            throw new BackupFailedException($"تعذّر تشغيل {label}: الأداة غير موجودة أو غير قابلة للتشغيل ({ToolPath(tool)}).", ex);
        }

        return process;
    }

    private async Task<string> RunAsync(string tool, IEnumerable<string> arguments, string label, CancellationToken cancellationToken)
    {
        var process = StartProcess(tool, arguments, label, redirectInput: false);
        using (process)
        {
            var output = new StringBuilder();
            var errors = new StringBuilder();
            process.OutputDataReceived += (_, e) => Append(output, e.Data);
            process.ErrorDataReceived += (_, e) => Append(errors, e.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(Timeout);
            try
            {
                await process.WaitForExitAsync(limit.Token);
                process.WaitForExit(); // flushes the redirected streams
            }
            catch (OperationCanceledException)
            {
                Kill(process);
                throw;
            }

            if (process.ExitCode != 0)
            {
                var detail = Tail(errors.ToString());
                logger.LogError("{Label} exited with {Code}: {Detail}", label, process.ExitCode, detail);
                throw new BackupFailedException($"فشل {label} (الرمز {process.ExitCode}): {detail}");
            }

            return output.ToString();
        }
    }

    private static void Append(StringBuilder builder, string? line)
    {
        if (line is not null)
        {
            lock (builder)
            {
                builder.AppendLine(line);
            }
        }
    }

    private static string Tail(string text)
    {
        text = text.Trim();
        return text.Length <= StderrKept ? text : text[^StderrKept..];
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // already gone
        }
    }

    [GeneratedRegex(@"(\d+)(?:\.\d+)*")]
    private static partial Regex VersionPattern();
}
