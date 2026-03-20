using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Syrinxia.Api.Domain;

namespace Syrinxia.Api.Infrastructure.Data.Config;

public class AnalyticsSnapshotConfiguration : IEntityTypeConfiguration<AnalyticsSnapshot>
{
    public void Configure(EntityTypeBuilder<AnalyticsSnapshot> builder)
    {
        builder.ToTable("analytics_snapshots");

        builder.HasKey(a => a.Lock);
        builder.Property(a => a.Lock).HasColumnName("lock");

        builder.Property(a => a.TotalFiles).HasColumnName("total_files");
        builder.Property(a => a.ReadyFiles).HasColumnName("ready_files");
        builder.Property(a => a.FailedFiles).HasColumnName("failed_files");
        builder.Property(a => a.TotalJobs).HasColumnName("total_jobs");
        builder.Property(a => a.CompletedJobs).HasColumnName("completed_jobs");
        builder.Property(a => a.FailedJobs).HasColumnName("failed_jobs");
        builder.Property(a => a.CancelledJobs).HasColumnName("cancelled_jobs");
        builder.Property(a => a.AvgWaveformDurationMs).HasColumnName("avg_waveform_duration_ms");
        builder.Property(a => a.AvgAnalysisDurationMs).HasColumnName("avg_analysis_duration_ms");
        builder.Property(a => a.AvgSpectrogramDurationMs).HasColumnName("avg_spectrogram_duration_ms");
        builder.Property(a => a.AvgTranscodeDurationMs).HasColumnName("avg_transcode_duration_ms");
        builder.Property(a => a.AvgNormalizeDurationMs).HasColumnName("avg_normalize_duration_ms");
        builder.Property(a => a.JobsByCodec).HasColumnName("jobs_by_codec").HasColumnType("jsonb");
        builder.Property(a => a.JobsByType).HasColumnName("jobs_by_type").HasColumnType("jsonb");
        builder.Property(a => a.AvgAudioDurationSec).HasColumnName("avg_audio_duration_sec");
        builder.Property(a => a.SnapshotAt).HasColumnName("snapshot_at");

        // Seed the singleton row — static date required, DateTimeOffset.UtcNow is non-deterministic
        builder.HasData(new AnalyticsSnapshot
        {
            SnapshotAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        });
    }
}

public class DeadLetterMessageConfiguration : IEntityTypeConfiguration<DeadLetterMessage>
{
    public void Configure(EntityTypeBuilder<DeadLetterMessage> builder)
    {
        builder.ToTable("dead_letter_messages");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");
        builder.Property(d => d.Queue).HasColumnName("queue").HasMaxLength(100).IsRequired();
        builder.Property(d => d.RoutingKey).HasColumnName("routing_key").HasMaxLength(100).IsRequired();
        builder.Property(d => d.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.Property(d => d.Error).HasColumnName("error");
        builder.Property(d => d.CreatedAt).HasColumnName("created_at");
    }
}
