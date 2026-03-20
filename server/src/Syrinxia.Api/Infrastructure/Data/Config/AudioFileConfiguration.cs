using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Syrinxia.Api.Domain;

namespace Syrinxia.Api.Infrastructure.Data.Config;

public class AudioFileConfiguration : IEntityTypeConfiguration<AudioFile>
{
    public void Configure(EntityTypeBuilder<AudioFile> builder)
    {
        builder.ToTable("audio_files");

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).HasColumnName("id");
        builder.Property(f => f.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(f => f.Status).HasColumnName("status")
            .HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property(f => f.OriginalFilename).HasColumnName("original_filename").IsRequired();
        builder.Property(f => f.InputS3Key).HasColumnName("input_s3_key").IsRequired();
        builder.HasIndex(f => f.InputS3Key).IsUnique();
        builder.Property(f => f.FileSizeBytes).HasColumnName("file_size_bytes");

        builder.Property(f => f.WaveformDone).HasColumnName("waveform_done");
        builder.Property(f => f.AnalysisDone).HasColumnName("analysis_done");
        builder.Property(f => f.SpectrogramDone).HasColumnName("spectrogram_done");

        builder.Property(f => f.Peaks).HasColumnName("peaks").HasColumnType("jsonb");
        // peaks_count is computed in PostgreSQL — map as computed, no C# property needed
        builder.Property<int?>("PeaksCount").HasColumnName("peaks_count")
            .HasComputedColumnSql("jsonb_array_length(peaks)", stored: true)
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(f => f.DurationSec).HasColumnName("duration_sec");
        builder.Property(f => f.SampleRate).HasColumnName("sample_rate");
        builder.Property(f => f.Channels).HasColumnName("channels");
        builder.Property(f => f.Bitrate).HasColumnName("bitrate");
        builder.Property(f => f.Codec).HasColumnName("codec").HasMaxLength(50);
        builder.Property(f => f.LoudnessLufs).HasColumnName("loudness_lufs");
        builder.Property(f => f.TruePeakDb).HasColumnName("true_peak_db");
        builder.Property(f => f.Lra).HasColumnName("lra");
        builder.Property(f => f.MeanVolumeDb).HasColumnName("mean_volume_db");
        builder.Property(f => f.MaxVolumeDb).HasColumnName("max_volume_db");

        builder.Property(f => f.SpectrogramS3Key).HasColumnName("spectrogram_s3_key");

        builder.Property(f => f.WaveformDurationMs).HasColumnName("waveform_duration_ms");
        builder.Property(f => f.AnalysisDurationMs).HasColumnName("analysis_duration_ms");
        builder.Property(f => f.SpectrogramDurationMs).HasColumnName("spectrogram_duration_ms");

        builder.Property(f => f.ErrorMessage).HasColumnName("error_message");
        builder.Property(f => f.CreatedAt).HasColumnName("created_at");
        builder.Property(f => f.UpdatedAt).HasColumnName("updated_at");
        builder.Property(f => f.DeletedAt).HasColumnName("deleted_at");

        builder.HasOne(f => f.User).WithMany().HasForeignKey(f => f.UserId);
        builder.HasMany(f => f.Jobs).WithOne(j => j.AudioFile).HasForeignKey(j => j.AudioFileId);

        builder.HasIndex(f => new { f.UserId, f.Status, f.CreatedAt })
            .HasDatabaseName("audio_files_user_status_idx")
            .HasFilter("deleted_at IS NULL");
    }
}
