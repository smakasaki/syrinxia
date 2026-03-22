using Syrinxia.Messages;

namespace Syrinxia.Workers.Domain;

public class AudioFile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public FileStatus Status { get; set; }
    public string OriginalFilename { get; set; } = string.Empty;
    public string InputS3Key { get; set; } = string.Empty;

    public bool WaveformDone { get; set; }
    public bool AnalysisDone { get; set; }
    public bool SpectrogramDone { get; set; }

    public string? Peaks { get; set; }
    public double? DurationSec { get; set; }
    public int? SampleRate { get; set; }
    public int? Channels { get; set; }
    public int? Bitrate { get; set; }
    public string? Codec { get; set; }
    public double? LoudnessLufs { get; set; }
    public double? TruePeakDb { get; set; }
    public double? Lra { get; set; }
    public double? MeanVolumeDb { get; set; }
    public double? MaxVolumeDb { get; set; }
    public string? SpectrogramS3Key { get; set; }

    public long? WaveformDurationMs { get; set; }
    public long? AnalysisDurationMs { get; set; }
    public long? SpectrogramDurationMs { get; set; }

    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}

public class Job
{
    public Guid Id { get; set; }
    public Guid AudioFileId { get; set; }
    public Guid UserId { get; set; }
    public JobType Type { get; set; }
    public JobStatus Status { get; set; }
    public string Params { get; set; } = "{}";
    public string? OutputS3Key { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public AudioFile? AudioFile { get; set; }
}

public class JobEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? FileId { get; set; }
    public Guid? JobId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? Worker { get; set; }
    public string? Payload { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class AnalyticsSnapshot
{
    public bool Lock { get; set; } = true;
    public long TotalFiles { get; set; }
    public long ReadyFiles { get; set; }
    public long FailedFiles { get; set; }
    public long TotalJobs { get; set; }
    public long CompletedJobs { get; set; }
    public long FailedJobs { get; set; }
    public long CancelledJobs { get; set; }
    public double AvgWaveformDurationMs { get; set; }
    public double AvgAnalysisDurationMs { get; set; }
    public double AvgSpectrogramDurationMs { get; set; }
    public double AvgTranscodeDurationMs { get; set; }
    public double AvgNormalizeDurationMs { get; set; }
    public string JobsByCodec { get; set; } = "{}";
    public string JobsByType { get; set; } = "{}";
    public double AvgAudioDurationSec { get; set; }
    public DateTimeOffset SnapshotAt { get; set; }
}
