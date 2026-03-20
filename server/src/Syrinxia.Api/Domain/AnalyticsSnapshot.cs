namespace Syrinxia.Api.Domain;

/// <summary>Singleton analytics row. Always one row with Lock = true.</summary>
public class AnalyticsSnapshot
{
    public bool Lock { get; init; } = true;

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

    // JSON: {"mp3": 42, "wav": 18}
    public string JobsByCodec { get; set; } = "{}";
    // JSON: {"TRANSCODE": 60, "NORMALIZE": 20}
    public string JobsByType { get; set; } = "{}";

    public double AvgAudioDurationSec { get; set; }
    public DateTimeOffset SnapshotAt { get; set; } = DateTimeOffset.UtcNow;
}
