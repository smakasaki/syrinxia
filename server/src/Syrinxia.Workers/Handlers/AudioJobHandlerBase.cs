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

/// <summary>
/// Template method base class for audio job handlers (Transcode, Normalize).
/// Subclasses implement only the job-specific processing step.
/// </summary>
public abstract partial class AudioJobHandlerBase(
    WorkersDbContext db,
    IAmazonS3 s3,
    IOptions<S3Options> s3Options,
    ILogger logger)
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Job {JobId} ({JobType}) completed")]
    private static partial void LogCompleted(ILogger logger, Guid jobId, string jobType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Job {JobId} ({JobType}) failed: {Reason}")]
    private static partial void LogFailed(ILogger logger, Guid jobId, string jobType, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {JobId} ({JobType}) failed unexpectedly")]
    private static partial void LogError(ILogger logger, Exception ex, Guid jobId, string jobType);

    protected abstract string JobType { get; }

    /// <summary>
    /// Performs the job-specific ffmpeg operation.
    /// Returns the output S3 key on success.
    /// Throws <see cref="JobFailedException"/> when ffmpeg fails with a recoverable error.
    /// </summary>
    protected abstract Task<string> ExecuteJobAsync(
        Job job, string tmpInputPath, string bucket, CancellationToken ct);

    public async Task Handle(JobCreatedEvent evt, CancellationToken ct)
    {
        if (!string.Equals(evt.JobType, JobType, StringComparison.OrdinalIgnoreCase)) return;

        var job = await db.Jobs
            .Include(j => j.AudioFile)
            .FirstOrDefaultAsync(j => j.Id == evt.JobId, ct);
        if (job?.AudioFile is null) return;

        job.Status = JobStatus.InProgress;
        job.StartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var tmpInput = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            var bucket = s3Options.Value.Bucket;
            var response = await s3.GetObjectAsync(bucket, job.AudioFile.InputS3Key, ct);
            await using (var fs = File.OpenWrite(tmpInput))
                await response.ResponseStream.CopyToAsync(fs, ct);

            var outputS3Key = await ExecuteJobAsync(job, tmpInput, bucket, ct);

            job.Status = JobStatus.Completed;
            job.CompletedAt = DateTimeOffset.UtcNow;
            job.OutputS3Key = outputS3Key;
            await db.SaveChangesAsync(ct);

            LogCompleted(logger, job.Id, JobType);
        }
        catch (JobFailedException ex)
        {
            LogFailed(logger, evt.JobId, JobType, ex.Message);
            MarkFailed(job, ex.Message);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogError(logger, ex, evt.JobId, JobType);
            MarkFailed(job, ex.Message);
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            if (File.Exists(tmpInput)) File.Delete(tmpInput);
        }
    }

    protected async Task<string> UploadOutputAsync(
        string localPath, string bucket, string s3Key, string? contentType, CancellationToken ct)
    {
        await using var fs = File.OpenRead(localPath);
        var req = new PutObjectRequest
        {
            BucketName = bucket,
            Key = s3Key,
            InputStream = fs,
            UseChunkEncoding = false
        };
        if (contentType is not null) req.ContentType = contentType;
        await s3.PutObjectAsync(req, ct);
        return s3Key;
    }

    private static void MarkFailed(Job job, string message)
    {
        job.Status = JobStatus.Failed;
        job.FailedAt = DateTimeOffset.UtcNow;
        job.ErrorMessage = message[..Math.Min(500, message.Length)];
    }
}
