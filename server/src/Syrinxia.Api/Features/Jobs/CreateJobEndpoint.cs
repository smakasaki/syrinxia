using System.Security.Claims;
using System.Text.Json;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;
using Wolverine;

namespace Syrinxia.Api.Features.Jobs;

public sealed class CreateJobRequest
{
    public Guid FileId { get; init; }
    public string Type { get; init; } = string.Empty;
    public JsonElement? Params { get; init; }
}

public sealed class JobDto
{
    public Guid Id { get; init; }
    public Guid FileId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Params { get; init; } = "{}";
    public string? OutputS3Key { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public class CreateJobEndpoint(AppDbContext db, IMessageBus bus)
    : Endpoint<CreateJobRequest, Results<Created<JobDto>, NotFound, BadRequest<string>>>
{
    public override void Configure()
    {
        Post("/files/{FileId}/jobs");
        Tags("Jobs");
    }

    public override async Task<Results<Created<JobDto>, NotFound, BadRequest<string>>> ExecuteAsync(
        CreateJobRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var file = await db.AudioFiles
            .Where(f => f.Id == req.FileId && f.UserId == userId && f.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (file is null) return TypedResults.NotFound();

        if (!Enum.TryParse<JobType>(req.Type, ignoreCase: true, out var jobType))
            return TypedResults.BadRequest($"Unknown job type '{req.Type}'. Valid values: Transcode, Normalize.");

        var paramsJson = req.Params.HasValue ? req.Params.Value.GetRawText() : "{}";

        var job = new Job
        {
            AudioFileId = req.FileId,
            UserId = userId,
            Type = jobType,
            Status = JobStatus.Pending,
            Params = paramsJson
        };

        db.Jobs.Add(job);
        await db.SaveChangesAsync(ct);

        await bus.PublishAsync(new JobCreatedEvent(job.Id, req.FileId, req.Type, paramsJson));

        return TypedResults.Created($"/jobs/{job.Id}", ToDto(job));
    }

    internal static JobDto ToDto(Job job) => new()
    {
        Id = job.Id,
        FileId = job.AudioFileId,
        Type = job.Type.ToString(),
        Status = job.Status.ToString(),
        Params = job.Params,
        OutputS3Key = job.OutputS3Key,
        CreatedAt = job.CreatedAt,
        UpdatedAt = job.UpdatedAt
    };
}
