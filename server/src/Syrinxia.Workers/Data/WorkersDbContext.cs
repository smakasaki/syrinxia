using Microsoft.EntityFrameworkCore;
using Syrinxia.Workers.Domain;

namespace Syrinxia.Workers.Data;

/// <summary>
/// Minimal DbContext for workers — targets the same PostgreSQL schema as Syrinxia.Api.
/// Workers only need to read/update AudioFiles and Jobs.
/// </summary>
public class WorkersDbContext(DbContextOptions<WorkersDbContext> options) : DbContext(options)
{
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            if (entry.Entity is AudioFile af) af.UpdatedAt = now;
            else if (entry.Entity is Job j) j.UpdatedAt = now;
        }
        return base.SaveChangesAsync(cancellationToken);
    }

    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobEvent> JobEvents => Set<JobEvent>();
    public DbSet<AnalyticsSnapshot> AnalyticsSnapshots => Set<AnalyticsSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AudioFile>(b =>
        {
            b.ToTable("audio_files");
            b.HasKey(f => f.Id);
            b.Property(f => f.Id).HasColumnName("id");
            b.Property(f => f.UserId).HasColumnName("user_id");
            b.Property(f => f.Status).HasColumnName("status").HasConversion<string>();
            b.Property(f => f.OriginalFilename).HasColumnName("original_filename");
            b.Property(f => f.InputS3Key).HasColumnName("input_s3_key");
            b.Property(f => f.WaveformDone).HasColumnName("waveform_done");
            b.Property(f => f.AnalysisDone).HasColumnName("analysis_done");
            b.Property(f => f.SpectrogramDone).HasColumnName("spectrogram_done");
            b.Property(f => f.Peaks).HasColumnName("peaks").HasColumnType("jsonb");
            b.Property(f => f.DurationSec).HasColumnName("duration_sec");
            b.Property(f => f.SampleRate).HasColumnName("sample_rate");
            b.Property(f => f.Channels).HasColumnName("channels");
            b.Property(f => f.Bitrate).HasColumnName("bitrate");
            b.Property(f => f.Codec).HasColumnName("codec");
            b.Property(f => f.LoudnessLufs).HasColumnName("loudness_lufs");
            b.Property(f => f.TruePeakDb).HasColumnName("true_peak_db");
            b.Property(f => f.Lra).HasColumnName("lra");
            b.Property(f => f.MeanVolumeDb).HasColumnName("mean_volume_db");
            b.Property(f => f.MaxVolumeDb).HasColumnName("max_volume_db");
            b.Property(f => f.SpectrogramS3Key).HasColumnName("spectrogram_s3_key");
            b.Property(f => f.WaveformDurationMs).HasColumnName("waveform_duration_ms");
            b.Property(f => f.AnalysisDurationMs).HasColumnName("analysis_duration_ms");
            b.Property(f => f.SpectrogramDurationMs).HasColumnName("spectrogram_duration_ms");
            b.Property(f => f.ErrorMessage).HasColumnName("error_message");
            b.Property(f => f.UpdatedAt).HasColumnName("updated_at");
            b.Property(f => f.CreatedAt).HasColumnName("created_at");
            b.Property(f => f.DeletedAt).HasColumnName("deleted_at");
            b.Ignore("PeaksCount"); // computed column, read-only
        });

        modelBuilder.Entity<Job>(b =>
        {
            b.ToTable("jobs");
            b.HasKey(j => j.Id);
            b.Property(j => j.Id).HasColumnName("id");
            b.Property(j => j.AudioFileId).HasColumnName("audio_file_id");
            b.Property(j => j.UserId).HasColumnName("user_id");
            b.Property(j => j.Type).HasColumnName("type").HasConversion<string>();
            b.Property(j => j.Status).HasColumnName("status").HasConversion<string>();
            b.Property(j => j.Params).HasColumnName("params").HasColumnType("jsonb");
            b.Property(j => j.OutputS3Key).HasColumnName("output_s3_key");
            b.Property(j => j.ErrorMessage).HasColumnName("error_message");
            b.Property(j => j.CreatedAt).HasColumnName("created_at");
            b.Property(j => j.UpdatedAt).HasColumnName("updated_at");
            b.Property(j => j.StartedAt).HasColumnName("started_at");
            b.Property(j => j.CompletedAt).HasColumnName("completed_at");
            b.Property(j => j.FailedAt).HasColumnName("failed_at");
            b.Property(j => j.DeletedAt).HasColumnName("deleted_at");
            b.HasOne(j => j.AudioFile).WithMany().HasForeignKey(j => j.AudioFileId);
        });

        modelBuilder.Entity<JobEvent>(b =>
        {
            b.ToTable("job_events");
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).HasColumnName("id");
            b.Property(e => e.FileId).HasColumnName("file_id");
            b.Property(e => e.JobId).HasColumnName("job_id");
            b.Property(e => e.EventType).HasColumnName("event_type");
            b.Property(e => e.Worker).HasColumnName("worker");
            b.Property(e => e.Payload).HasColumnName("payload").HasColumnType("jsonb");
            b.Property(e => e.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AnalyticsSnapshot>(b =>
        {
            b.ToTable("analytics_snapshots");
            b.HasKey(a => a.Lock);
            b.Property(a => a.Lock).HasColumnName("lock");
            b.Property(a => a.TotalFiles).HasColumnName("total_files");
            b.Property(a => a.ReadyFiles).HasColumnName("ready_files");
            b.Property(a => a.FailedFiles).HasColumnName("failed_files");
            b.Property(a => a.TotalJobs).HasColumnName("total_jobs");
            b.Property(a => a.CompletedJobs).HasColumnName("completed_jobs");
            b.Property(a => a.FailedJobs).HasColumnName("failed_jobs");
            b.Property(a => a.CancelledJobs).HasColumnName("cancelled_jobs");
            b.Property(a => a.AvgWaveformDurationMs).HasColumnName("avg_waveform_duration_ms");
            b.Property(a => a.AvgAnalysisDurationMs).HasColumnName("avg_analysis_duration_ms");
            b.Property(a => a.AvgSpectrogramDurationMs).HasColumnName("avg_spectrogram_duration_ms");
            b.Property(a => a.AvgTranscodeDurationMs).HasColumnName("avg_transcode_duration_ms");
            b.Property(a => a.AvgNormalizeDurationMs).HasColumnName("avg_normalize_duration_ms");
            b.Property(a => a.JobsByCodec).HasColumnName("jobs_by_codec").HasColumnType("jsonb");
            b.Property(a => a.JobsByType).HasColumnName("jobs_by_type").HasColumnType("jsonb");
            b.Property(a => a.AvgAudioDurationSec).HasColumnName("avg_audio_duration_sec");
            b.Property(a => a.SnapshotAt).HasColumnName("snapshot_at");
        });
    }
}
