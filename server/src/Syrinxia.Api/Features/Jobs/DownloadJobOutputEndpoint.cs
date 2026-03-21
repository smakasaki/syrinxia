using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Syrinxia.Api.Features.Files;
using Syrinxia.Api.Infrastructure;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Contracts;

namespace Syrinxia.Api.Features.Jobs;

public sealed class DownloadJobOutputRequest
{
    public Guid Id { get; init; }
}

public class DownloadJobOutputEndpoint(AppDbContext db, IS3PresignService presign, IOptions<S3Options> s3Options)
    : Endpoint<DownloadJobOutputRequest, Results<Ok<PresignedUrlResponse>, NotFound, BadRequest<string>>>
{
    public override void Configure()
    {
        Get("/jobs/{Id}/output");
        Tags("Jobs");
    }

    public override async Task<Results<Ok<PresignedUrlResponse>, NotFound, BadRequest<string>>> ExecuteAsync(
        DownloadJobOutputRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var job = await db.Jobs
            .Where(j => j.Id == req.Id && j.UserId == userId && j.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (job is null) return TypedResults.NotFound();

        if (job.Status != JobStatus.Completed || string.IsNullOrEmpty(job.OutputS3Key))
            return TypedResults.BadRequest("Job output is not available yet.");

        var url = await presign.PresignGetAsync(s3Options.Value.Bucket, job.OutputS3Key, TimeSpan.FromMinutes(15));
        return TypedResults.Ok(new PresignedUrlResponse { Url = url });
    }
}
