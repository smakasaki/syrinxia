using Amazon.S3;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;
using System.Text.Json;

namespace Syrinxia.Workers.Handlers;

public sealed class NormalizeHandler(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger<NormalizeHandler> logger)
    : AudioJobHandlerBase(db, s3, s3Options, logger)
{
    private const double MinLufs = -70.0;
    private const double MaxLufs = 0.0;
    private const double MinTruePeak = -70.0;
    private const double MaxTruePeak = 0.0;

    protected override string JobType => "Normalize";

    protected override async Task<string> ExecuteJobAsync(Job job, string tmpInputPath, string bucket, CancellationToken ct)
    {
        var @params = JsonDocument.Parse(job.Params).RootElement;
        var targetLufs = @params.TryGetProperty("target_lufs", out var tl) ? tl.GetDouble() : -16.0;
        var truePeak = @params.TryGetProperty("true_peak", out var tp) ? tp.GetDouble() : -1.5;

        if (targetLufs is < MinLufs or > MaxLufs)
            throw new JobFailedException($"target_lufs must be between {MinLufs} and {MaxLufs}.");

        if (truePeak is < MinTruePeak or > MaxTruePeak)
            throw new JobFailedException($"true_peak must be between {MinTruePeak} and {MaxTruePeak}.");

        var tmpOutput = Path.ChangeExtension(tmpInputPath, ".normalized.mp3");
        try
        {
            var (_, stderr, exitCode) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInputPath}\" -af loudnorm=I={targetLufs}:TP={truePeak}:LRA=11:print_format=summary -y \"{tmpOutput}\"", ct);

            if (exitCode != 0)
                throw new JobFailedException(stderr[..Math.Min(500, stderr.Length)]);

            var s3Key = $"jobs/{job.Id}/normalized.mp3";
            return await UploadOutputAsync(tmpOutput, bucket, s3Key, "audio/mpeg", ct);
        }
        finally
        {
            if (File.Exists(tmpOutput)) File.Delete(tmpOutput);
        }
    }
}
