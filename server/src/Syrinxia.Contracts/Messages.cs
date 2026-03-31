namespace Syrinxia.Messages;

public record FileUploadedEvent(Guid FileId, string S3Key, Guid UserId);

public record AnalysisCompletedEvent(Guid FileId, string S3Key);

public record JobCreatedEvent(Guid JobId, Guid FileId, string JobType, string ParamsJson);

public record RefreshAnalyticsCommand;
