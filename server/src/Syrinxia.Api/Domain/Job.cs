using Syrinxia.Messages;

namespace Syrinxia.Api.Domain;

public class Job
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid AudioFileId { get; init; }
    public Guid UserId { get; init; }
    public JobType Type { get; init; }
    public JobStatus Status { get; set; } = JobStatus.Pending;

    public string Params { get; set; } = "{}";

    public string? OutputS3Key { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public AudioFile? AudioFile { get; set; }
    public ApplicationUser? User { get; set; }
    public ICollection<JobEvent> Events { get; set; } = [];
}

public class JobEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid? FileId { get; init; }
    public Guid? JobId { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string? Worker { get; init; }
    public string? Payload { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
