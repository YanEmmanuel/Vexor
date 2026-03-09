using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Vexor.Abstractions;

namespace Vexor.Execution;

public sealed class ProcessRunner : IProcessRunner
{
    public async Task<ProcessRunResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Func<string, Task>? standardOutputHandler = null,
        Func<string, Task>? standardErrorHandler = null,
        CancellationToken cancellationToken = default)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException)
        {
            return new ProcessRunResult
            {
                ExitCode = 1,
                ErrorMessage = $"Unable to start '{fileName}'. Ensure FFmpeg is installed and available on PATH."
            };
        }

        var standardOutputBuilder = new StringBuilder();
        var standardErrorBuilder = new StringBuilder();
        var standardOutputTask = ReadStreamAsync(
            process.StandardOutput,
            standardOutputBuilder,
            standardOutputHandler,
            cancellationToken);
        var standardErrorTask = ReadStreamAsync(
            process.StandardError,
            standardErrorBuilder,
            standardErrorHandler,
            cancellationToken);

        await process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(standardOutputTask, standardErrorTask);

        return new ProcessRunResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = standardOutputBuilder.ToString(),
            StandardError = standardErrorBuilder.ToString()
        };
    }

    private static async Task ReadStreamAsync(
        StreamReader reader,
        StringBuilder builder,
        Func<string, Task>? handler,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await reader.ReadLineAsync();

            if (line is null)
            {
                break;
            }

            builder.AppendLine(line);

            if (handler is not null)
            {
                await handler(line);
            }
        }
    }
}
