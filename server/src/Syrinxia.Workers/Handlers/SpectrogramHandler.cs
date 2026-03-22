using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;

namespace Syrinxia.Workers.Handlers;

public partial class SpectrogramHandler(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger<SpectrogramHandler> logger)
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Generating spectrogram for file {FileId}")]
    private static partial void LogGeneratingSpectrogram(ILogger logger, Guid fileId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Spectrogram generation failed for {FileId}: {Stderr}")]
    private static partial void LogSpectrogramFailed(ILogger logger, Guid fileId, string stderr);

    [LoggerMessage(Level = LogLevel.Information, Message = "Spectrogram done for {FileId} in {Ms}ms")]
    private static partial void LogSpectrogramDone(ILogger logger, Guid fileId, long ms);

    public async Task Handle(AnalysisCompletedEvent evt, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        LogGeneratingSpectrogram(logger, evt.FileId);

        var file = await db.AudioFiles.FirstOrDefaultAsync(f => f.Id == evt.FileId, ct);
        if (file is null) return;

        var bucket = s3Options.Value.Bucket;
        var tmpInput = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var tmpPng = Path.ChangeExtension(tmpInput, ".png");

        try
        {
            var response = await s3.GetObjectAsync(bucket, evt.S3Key, ct);
            await using (var fs = File.OpenWrite(tmpInput))
                await response.ResponseStream.CopyToAsync(fs, ct);

            var (_, stderr, exitCode) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInput}\" -lavfi showspectrumpic=s=1200x400:color=intensity -y \"{tmpPng}\"", ct);

            if (exitCode != 0 || !File.Exists(tmpPng))
            {
                LogSpectrogramFailed(logger, evt.FileId, stderr);
                file.ErrorMessage = $"spectrogram: {stderr[..Math.Min(300, stderr.Length)]}";
                await db.SaveChangesAsync(ct);
                return;
            }

            var s3Key = $"files/{evt.FileId}/spectrogram.png";
            await using (var fs = File.OpenRead(tmpPng))
            {
                await s3.PutObjectAsync(new PutObjectRequest
                {
                    BucketName = bucket,
                    Key = s3Key,
                    InputStream = fs,
                    ContentType = "image/png",
                    UseChunkEncoding = false
                }, ct);
            }

            file.SpectrogramS3Key = s3Key;
            file.SpectrogramDone = true;
            file.SpectrogramDurationMs = sw.ElapsedMilliseconds;

            if (file.WaveformDone && file.AnalysisDone)
                file.Status = FileStatus.Ready;

            db.JobEvents.Add(new JobEvent
            {
                FileId = evt.FileId,
                EventType = "spectrogram.done",
                Worker = "spectrogram"
            });

            await db.SaveChangesAsync(ct);
            LogSpectrogramDone(logger, evt.FileId, sw.ElapsedMilliseconds);
        }
        finally
        {
            if (File.Exists(tmpInput)) File.Delete(tmpInput);
            if (File.Exists(tmpPng)) File.Delete(tmpPng);
        }
    }
}
