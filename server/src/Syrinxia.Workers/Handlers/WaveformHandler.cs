using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;
using System.Text.Json;

namespace Syrinxia.Workers.Handlers;

public partial class WaveformHandler(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger<WaveformHandler> logger)
{
    private const int PeakCount = 1000;

    [LoggerMessage(Level = LogLevel.Information, Message = "Generating waveform for file {FileId}")]
    private static partial void LogGeneratingWaveform(ILogger logger, Guid fileId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "AudioFile {FileId} not found")]
    private static partial void LogFileNotFound(ILogger logger, Guid fileId);

    [LoggerMessage(Level = LogLevel.Error, Message = "ffmpeg failed for {FileId}: {Stderr}")]
    private static partial void LogFfmpegFailed(ILogger logger, Guid fileId, string stderr);

    [LoggerMessage(Level = LogLevel.Information, Message = "Waveform done for {FileId} in {Ms}ms")]
    private static partial void LogWaveformDone(ILogger logger, Guid fileId, long ms);

    public async Task Handle(FileUploadedEvent evt, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        LogGeneratingWaveform(logger, evt.FileId);

        var file = await db.AudioFiles.FirstOrDefaultAsync(f => f.Id == evt.FileId, ct);
        if (file is null)
        {
            LogFileNotFound(logger, evt.FileId);
            return;
        }

        var bucket = s3Options.Value.Bucket;
        var tmpInput = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var response = await s3.GetObjectAsync(bucket, evt.S3Key, ct);
            await using (var fs = File.OpenWrite(tmpInput))
                await response.ResponseStream.CopyToAsync(fs, ct);

            var tmpPcm = Path.ChangeExtension(tmpInput, ".pcm");
            var (_, stderr, exitCode) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInput}\" -ac 1 -ar 44100 -f f32le -y \"{tmpPcm}\"", ct);

            if (exitCode != 0)
            {
                LogFfmpegFailed(logger, evt.FileId, stderr);
                file.ErrorMessage = $"ffmpeg: {stderr[..Math.Min(500, stderr.Length)]}";
                await db.SaveChangesAsync(ct);
                return;
            }

            var peaks = WaveformCalculator.CalculatePeaksFromFile(tmpPcm, PeakCount);
            var peaksJson = JsonSerializer.Serialize(peaks);

            File.Delete(tmpPcm);

            file.Peaks = peaksJson;
            file.WaveformDone = true;
            file.WaveformDurationMs = sw.ElapsedMilliseconds;

            if (file.AnalysisDone && file.SpectrogramDone)
                file.Status = FileStatus.Ready;

            db.JobEvents.Add(new JobEvent
            {
                FileId = evt.FileId,
                EventType = "waveform.done",
                Worker = "waveform",
                Payload = JsonSerializer.Serialize(new { peaks_count = peaks.Length })
            });

            await db.SaveChangesAsync(ct);
            LogWaveformDone(logger, evt.FileId, sw.ElapsedMilliseconds);
        }
        finally
        {
            if (File.Exists(tmpInput)) File.Delete(tmpInput);
        }
    }
}
