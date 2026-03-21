using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Jobs;

public sealed class GetJobRequest
{
    public Guid Id { get; init; }
}

public class GetJobEndpoint(AppDbContext db)
    : Endpoint<GetJobRequest, Results<Ok<JobDto>, NotFound>>
{
    public override void Configure()
    {
        Get("/jobs/{Id}");
        Tags("Jobs");
    }

    public override async Task<Results<Ok<JobDto>, NotFound>> ExecuteAsync(GetJobRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var job = await db.Jobs
            .Where(j => j.Id == req.Id && j.UserId == userId && j.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (job is null) return TypedResults.NotFound();

        return TypedResults.Ok(CreateJobEndpoint.ToDto(job));
    }
}
