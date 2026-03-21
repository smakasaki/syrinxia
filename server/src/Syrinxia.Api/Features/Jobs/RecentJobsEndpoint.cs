using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;
using System.Security.Claims;

namespace Syrinxia.Api.Features.Jobs;

public sealed class RecentJobsRequest
{
    public int Limit { get; init; } = 8;
}

public sealed class RecentJobDto
{
    public Guid Id { get; init; }
    public Guid FileId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? OutputS3Key { get; init; }
    public string OriginalFilename { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public class RecentJobsEndpoint(AppDbContext db)
    : Endpoint<RecentJobsRequest, Ok<List<RecentJobDto>>>
{
    public override void Configure()
    {
        Get("/jobs/recent");
        Tags("Jobs");
    }

    public override async Task<Ok<List<RecentJobDto>>> ExecuteAsync(RecentJobsRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = Guid.Parse(userIdStr!);

        var limit = Math.Clamp(req.Limit, 1, 50);

        var jobs = await db.Jobs
            .Where(j => j.UserId == userId && j.DeletedAt == null)
            .Include(j => j.AudioFile)
            .OrderByDescending(j => j.CreatedAt)
            .Take(limit)
            .Select(j => new RecentJobDto
            {
                Id = j.Id,
                FileId = j.AudioFileId,
                Type = j.Type.ToString(),
                Status = j.Status.ToString(),
                OutputS3Key = j.OutputS3Key,
                OriginalFilename = j.AudioFile != null ? j.AudioFile.OriginalFilename : string.Empty,
                CreatedAt = j.CreatedAt,
                UpdatedAt = j.UpdatedAt,
            })
            .ToListAsync(ct);

        return TypedResults.Ok(jobs);
    }
}
