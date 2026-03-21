using System.Security.Claims;
using Amazon.S3;
using Amazon.S3.Model;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Api.Security;
using Syrinxia.Contracts;
using Wolverine;

namespace Syrinxia.Api.Features.Files;

public sealed class UploadFileRequest
{
    public IFormFile File { get; set; } = null!;
}

public class UploadFileEndpoint(AppDbContext db, IAmazonS3 s3, IMessageBus bus, IOptions<S3Options> s3Options, ILogger<UploadFileEndpoint> logger)
    : Endpoint<UploadFileRequest, Created<AudioFileDto>>
{
    private static readonly HashSet<string> AllowedContentTypes =
    [
        "audio/mpeg", "audio/mp3", "audio/wav", "audio/x-wav",
        "audio/flac", "audio/x-flac", "audio/aac", "audio/ogg",
        "audio/webm", "audio/mp4", "audio/x-m4a"
    ];

    private const long MaxFileSizeBytes = 500 * 1024 * 1024;

    public override void Configure()
    {
        Post("/files");
        Tags("Files");
        AllowFileUploads();
    }

    public override async Task<Created<AudioFileDto>> ExecuteAsync(UploadFileRequest req, CancellationToken ct)
    {
        var file = req.File;

        if (file.Length == 0)
            ThrowError(r => r.File, "File is empty.");

        if (file.Length > MaxFileSizeBytes)
            ThrowError(r => r.File, $"File exceeds maximum size of {MaxFileSizeBytes / 1024 / 1024} MB.");

        var contentType = file.ContentType.ToLowerInvariant();
        if (!AllowedContentTypes.Contains(contentType))
            ThrowError(r => r.File, $"Unsupported content type '{file.ContentType}'. Upload audio files only.");

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = Guid.Parse(userIdStr!);
        var fileId = Guid.NewGuid();
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var bucket = s3Options.Value.Bucket;
        var s3Key = $"files/{fileId}/original{ext}";

        using var stream = file.OpenReadStream();
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = s3Key,
            InputStream = stream,
            ContentType = file.ContentType,
            UseChunkEncoding = false
        }, ct);

        var audioFile = new AudioFile
        {
            Id = fileId,
            UserId = userId,
            OriginalFilename = file.FileName,
            FileSizeBytes = file.Length,
            InputS3Key = s3Key,
            Status = FileStatus.Analyzing
        };

        db.AudioFiles.Add(audioFile);
        await db.SaveChangesAsync(ct);

        await bus.PublishAsync(new FileUploadedEvent(audioFile.Id, s3Key, userId));

        SecurityAuditLog.UploadComplete(logger, userId, file.FileName, file.ContentType, file.Length);

        var dto = new AudioFileDto
        {
            Id = audioFile.Id,
            OriginalFilename = audioFile.OriginalFilename,
            Status = audioFile.Status.ToString(),
            DurationSec = audioFile.DurationSec,
            FileSizeBytes = audioFile.FileSizeBytes,
            CreatedAt = audioFile.CreatedAt
        };

        return TypedResults.Created($"/files/{audioFile.Id}", dto);
    }
}
