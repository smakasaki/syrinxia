using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Jobs;

public sealed class CancelJobRequest
{
    public Guid Id { get; init; }
}

public class CancelJobEndpoint(AppDbContext db)
    : Endpoint<CancelJobRequest, Results<Ok<JobDto>, NotFound, BadRequest<string>>>
{
    public override void Configure()
    {
        Delete("/jobs/{Id}");
        Tags("Jobs");
    }

    public override async Task<Results<Ok<JobDto>, NotFound, BadRequest<string>>> ExecuteAsync(
        CancelJobRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var job = await db.Jobs
            .Where(j => j.Id == req.Id && j.UserId == userId && j.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (job is null) return TypedResults.NotFound();

        if (job.Status is JobStatus.Completed or JobStatus.Failed or JobStatus.Cancelled)
            return TypedResults.BadRequest($"Cannot cancel a job in '{job.Status}' state.");

        job.Status = JobStatus.Cancelled;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(CreateJobEndpoint.ToDto(job));
    }
}
