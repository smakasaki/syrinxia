using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;
using System.Globalization;
using System.Text.Json;

namespace Syrinxia.Workers.Handlers;

public partial class AnalysisHandler(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger<AnalysisHandler> logger)
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Analyzing file {FileId}")]
    private static partial void LogAnalyzingFile(ILogger logger, Guid fileId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Analysis done for {FileId} in {Ms}ms")]
    private static partial void LogAnalysisDone(ILogger logger, Guid fileId, long ms);

    public async Task<AnalysisCompletedEvent?> Handle(FileUploadedEvent evt, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        LogAnalyzingFile(logger, evt.FileId);

        var file = await db.AudioFiles.FirstOrDefaultAsync(f => f.Id == evt.FileId, ct);
        if (file is null) return null;

        var bucket = s3Options.Value.Bucket;
        var tmpInput = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var response = await s3.GetObjectAsync(bucket, evt.S3Key, ct);
            await using (var fs = File.OpenWrite(tmpInput))
                await response.ResponseStream.CopyToAsync(fs, ct);

            var (probeOut, _, probeExit) = await FfmpegService.FfprobeAsync(
                $"-v quiet -print_format json -show_format -show_streams \"{tmpInput}\"", ct);

            if (probeExit != 0)
            {
                file.ErrorMessage = "ffprobe failed";
                await db.SaveChangesAsync(ct);
                return null;
            }

            var probe = JsonDocument.Parse(probeOut);
            var audioStream = probe.RootElement
                .GetProperty("streams").EnumerateArray()
                .FirstOrDefault(s => s.GetProperty("codec_type").GetString() == "audio");

            if (audioStream.ValueKind != JsonValueKind.Undefined)
            {
                file.DurationSec = audioStream.TryGetProperty("duration", out var dur)
                    ? double.Parse(dur.GetString() ?? "0", CultureInfo.InvariantCulture) : null;
                file.SampleRate = audioStream.TryGetProperty("sample_rate", out var sr)
                    ? int.Parse(sr.GetString() ?? "0", CultureInfo.InvariantCulture) : null;
                file.Channels = audioStream.TryGetProperty("channels", out var ch)
                    ? ch.GetInt32() : null;
                file.Codec = audioStream.TryGetProperty("codec_name", out var codec)
                    ? codec.GetString() : null;
                file.Bitrate = audioStream.TryGetProperty("bit_rate", out var br)
                    ? int.Parse(br.GetString() ?? "0", CultureInfo.InvariantCulture) / 1000 : null;
            }

            var (_, loudnessOut, _) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInput}\" -af ebur128=peak=true -f null -", ct);
            FfmpegOutputParser.ParseLoudness(loudnessOut, file);

            var (_, volumeOut, _) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInput}\" -af volumedetect -f null -", ct);
            FfmpegOutputParser.ParseVolume(volumeOut, file);

            file.AnalysisDone = true;
            file.AnalysisDurationMs = sw.ElapsedMilliseconds;

            if (file.WaveformDone && file.SpectrogramDone)
                file.Status = FileStatus.Ready;

            db.JobEvents.Add(new JobEvent
            {
                FileId = evt.FileId,
                EventType = "analysis.done",
                Worker = "analysis"
            });

            await db.SaveChangesAsync(ct);
            LogAnalysisDone(logger, evt.FileId, sw.ElapsedMilliseconds);

            return new AnalysisCompletedEvent(evt.FileId, evt.S3Key);
        }
        finally
        {
            if (File.Exists(tmpInput)) File.Delete(tmpInput);
        }
    }
}
