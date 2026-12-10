using System.Diagnostics;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Storage;

/// <summary>
/// V1: <see cref="IDwgConverter"/> over LibreDWG's <c>dwg2dxf</c>, run as a child process on temporary files that are always removed. A conversion that
/// takes longer than the limit (60 s) is killed. The program is only handed file paths made here, never the user's file name.
/// </summary>
public sealed class LibreDwgConverter(IOptions<DwgOptions> options, ILogger<LibreDwgConverter> logger) : IDwgConverter
{
    private static readonly Error Failed = Error.Failure("File.DwgConversionFailed", "تعذّر تحويل ملف DWG إلى DXF.");

    public async Task<Result<Stream>> ConvertToDxfAsync(Stream dwg, CancellationToken cancellationToken)
    {
        var directory = Directory.CreateTempSubdirectory("erp101-dwg-");
        try
        {
            var input = Path.Combine(directory.FullName, "in.dwg");
            var output = Path.Combine(directory.FullName, "out.dxf");
            await using (var file = File.Create(input))
            {
                await dwg.CopyToAsync(file, cancellationToken);
            }

            var exit = await RunAsync(options.Value, input, output, cancellationToken);
            // dwg2dxf exits non-zero for recoverable problems in odd drawings and still writes the file; only a critical code (128 and up) is a failure.
            if (exit is null || exit >= 128 || !File.Exists(output) || new FileInfo(output).Length == 0)
            {
                return Failed;
            }

            if (exit != 0)
            {
                logger.LogWarning("dwg2dxf exited with {Code} but wrote a file", exit);
            }

            var result = new MemoryStream();
            await using (var converted = File.OpenRead(output))
            {
                await converted.CopyToAsync(result, cancellationToken);
            }

            result.Position = 0;
            return result;
        }
        finally
        {
            try
            {
                directory.Delete(recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Could not remove the temporary folder {Path}", directory.FullName);
            }
        }
    }

    /// <summary>The exit code, or null when the program could not start or ran out of time.</summary>
    private async Task<int?> RunAsync(DwgOptions settings, string input, string output, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(settings.DwgConverterPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[] { "-y", "-o", output, input })
        {
            start.ArgumentList.Add(argument);
        }

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new InvalidOperationException("The converter did not start.");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            logger.LogError(ex, "Could not start the DWG converter {Path}", settings.DwgConverterPath);
            return null;
        }

        using (process)
        {
            // The output is read to the end so a chatty converter never blocks on a full pipe.
            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            var standard = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(TimeSpan.FromSeconds(settings.DwgConverterTimeoutSeconds));
            try
            {
                await process.WaitForExitAsync(limit.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
                cancellationToken.ThrowIfCancellationRequested();
                logger.LogWarning("The DWG converter ran longer than {Seconds} s and was stopped", settings.DwgConverterTimeoutSeconds);
                return null;
            }

            await Task.WhenAll(errors, standard);
            if (process.ExitCode != 0)
            {
                logger.LogWarning("dwg2dxf exit {Code}: {Message}", process.ExitCode, (await errors).Trim());
            }

            return process.ExitCode;
        }
    }
}
