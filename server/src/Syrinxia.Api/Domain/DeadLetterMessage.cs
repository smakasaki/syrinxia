namespace Syrinxia.Api.Domain;

public class DeadLetterMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Queue { get; init; } = string.Empty;
    public string RoutingKey { get; init; } = string.Empty;
    public string? Payload { get; init; }
    public string? Error { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
