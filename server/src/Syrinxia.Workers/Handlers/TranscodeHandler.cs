using Amazon.S3;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using Syrinxia.Workers.Services;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Syrinxia.Workers.Handlers;

public sealed partial class TranscodeHandler(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger<TranscodeHandler> logger)
    : AudioJobHandlerBase(db, s3, s3Options, logger)
{
    private static readonly HashSet<string> AllowedFormats = ["mp3", "wav", "flac", "aac"];

    [GeneratedRegex(@"^\d+k$")]
    private static partial Regex BitratePattern();

    protected override string JobType => "Transcode";

    protected override async Task<string> ExecuteJobAsync(Job job, string tmpInputPath, string bucket, CancellationToken ct)
    {
        var @params = JsonDocument.Parse(job.Params).RootElement;
        var format = (@params.TryGetProperty("format", out var fmt) ? fmt.GetString() ?? "mp3" : "mp3")
            .ToLowerInvariant();
        var bitrate = @params.TryGetProperty("bitrate", out var br) ? br.GetString() ?? "128k" : "128k";

        if (!AllowedFormats.Contains(format))
            throw new JobFailedException($"Unsupported format '{format}'. Allowed: mp3, wav, flac, aac.");

        if (!BitratePattern().IsMatch(bitrate))
            throw new JobFailedException($"Invalid bitrate '{bitrate}'. Expected format: <number>k (e.g. 128k).");

        var tmpOutput = Path.ChangeExtension(tmpInputPath, $".{format}");
        try
        {
            var (_, stderr, exitCode) = await FfmpegService.FfmpegAsync(
                $"-i \"{tmpInputPath}\" -b:a {bitrate} -y \"{tmpOutput}\"", ct);

            if (exitCode != 0)
                throw new JobFailedException(stderr[..Math.Min(500, stderr.Length)]);

            var s3Key = $"jobs/{job.Id}/output.{format}";
            return await UploadOutputAsync(tmpOutput, bucket, s3Key, contentType: null, ct);
        }
        finally
        {
            if (File.Exists(tmpOutput)) File.Delete(tmpOutput);
        }
    }
}
