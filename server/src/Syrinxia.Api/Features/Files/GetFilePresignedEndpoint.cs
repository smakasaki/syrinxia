using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Syrinxia.Api.Infrastructure;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Contracts;

namespace Syrinxia.Api.Features.Files;

public sealed class GetFileOriginalRequest
{
    public Guid Id { get; init; }
}

public sealed class GetFileSpectrogramRequest
{
    public Guid Id { get; init; }
}

public sealed class PresignedUrlResponse
{
    public string Url { get; init; } = string.Empty;
}

public class GetFileOriginalEndpoint(AppDbContext db, IS3PresignService presign, IOptions<S3Options> s3Options)
    : Endpoint<GetFileOriginalRequest, Results<Ok<PresignedUrlResponse>, NotFound>>
{
    public override void Configure()
    {
        Get("/files/{Id}/original");
        Tags("Files");
    }

    public override async Task<Results<Ok<PresignedUrlResponse>, NotFound>> ExecuteAsync(GetFileOriginalRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var file = await db.AudioFiles
            .Where(f => f.Id == req.Id && f.UserId == userId && f.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (file is null || string.IsNullOrEmpty(file.InputS3Key)) return TypedResults.NotFound();

        var url = await presign.PresignGetAsync(s3Options.Value.Bucket, file.InputS3Key, TimeSpan.FromMinutes(15));
        return TypedResults.Ok(new PresignedUrlResponse { Url = url });
    }
}

public class GetFileSpectrogramEndpoint(AppDbContext db, IS3PresignService presign, IOptions<S3Options> s3Options)
    : Endpoint<GetFileSpectrogramRequest, Results<Ok<PresignedUrlResponse>, NotFound>>
{
    public override void Configure()
    {
        Get("/files/{Id}/spectrogram");
        Tags("Files");
    }

    public override async Task<Results<Ok<PresignedUrlResponse>, NotFound>> ExecuteAsync(GetFileSpectrogramRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var file = await db.AudioFiles
            .Where(f => f.Id == req.Id && f.UserId == userId && f.DeletedAt == null && f.SpectrogramDone)
            .FirstOrDefaultAsync(ct);

        if (file is null || string.IsNullOrEmpty(file.SpectrogramS3Key)) return TypedResults.NotFound();

        var url = await presign.PresignGetAsync(s3Options.Value.Bucket, file.SpectrogramS3Key, TimeSpan.FromMinutes(15));
        return TypedResults.Ok(new PresignedUrlResponse { Url = url });
    }
}
