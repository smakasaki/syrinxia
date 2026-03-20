using Syrinxia.Messages;

namespace Syrinxia.Api.Domain;

public class AudioFile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public FileStatus Status { get; set; } = FileStatus.Uploading;

    public string OriginalFilename { get; set; } = string.Empty;
    public string InputS3Key { get; set; } = string.Empty;
    public long? FileSizeBytes { get; set; }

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

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; set; }

    public ApplicationUser? User { get; set; }
    public ICollection<Job> Jobs { get; set; } = [];
}
