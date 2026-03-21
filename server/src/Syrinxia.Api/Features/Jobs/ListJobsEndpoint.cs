using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Jobs;

public sealed class ListJobsRequest
{
    public Guid FileId { get; init; }
}

public class ListJobsEndpoint(AppDbContext db)
    : Endpoint<ListJobsRequest, Ok<List<JobDto>>>
{
    public override void Configure()
    {
        Get("/files/{FileId}/jobs");
        Tags("Jobs");
    }

    public override async Task<Ok<List<JobDto>>> ExecuteAsync(ListJobsRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var jobs = await db.Jobs
            .Where(j => j.AudioFileId == req.FileId && j.UserId == userId && j.DeletedAt == null)
            .OrderByDescending(j => j.CreatedAt)
            .Select(j => CreateJobEndpoint.ToDto(j))
            .ToListAsync(ct);

        return TypedResults.Ok(jobs);
    }
}
