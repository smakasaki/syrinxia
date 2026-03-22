using System.Diagnostics;
using System.Text;

namespace Syrinxia.Workers.Services;

/// <summary>Utility for running ffmpeg/ffprobe as subprocesses.</summary>
public static class FfmpegService
{
    public static async Task<(string stdout, string stderr, int exitCode)> RunAsync(
        string executable,
        string arguments,
        CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        process.OutputDataReceived += (_, e) => { if (e.Data != null) stdout.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) stderr.AppendLine(e.Data); };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(ct);

        return (stdout.ToString(), stderr.ToString(), process.ExitCode);
    }

    public static Task<(string stdout, string stderr, int exitCode)> FfmpegAsync(
        string arguments, CancellationToken ct = default)
        => RunAsync("ffmpeg", arguments, ct);

    public static Task<(string stdout, string stderr, int exitCode)> FfprobeAsync(
        string arguments, CancellationToken ct = default)
        => RunAsync("ffprobe", arguments, ct);
}
