using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Syrinxia.Api.Domain;

namespace Syrinxia.Api.Infrastructure.Data.Config;

public class JobConfiguration : IEntityTypeConfiguration<Job>
{
    public void Configure(EntityTypeBuilder<Job> builder)
    {
        builder.ToTable("jobs");

        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("id");
        builder.Property(j => j.AudioFileId).HasColumnName("audio_file_id").IsRequired();
        builder.Property(j => j.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(j => j.Type).HasColumnName("type")
            .HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(j => j.Status).HasColumnName("status")
            .HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(j => j.Params).HasColumnName("params").HasColumnType("jsonb").IsRequired();
        builder.Property(j => j.OutputS3Key).HasColumnName("output_s3_key");
        builder.Property(j => j.ErrorMessage).HasColumnName("error_message");
        builder.Property(j => j.CreatedAt).HasColumnName("created_at");
        builder.Property(j => j.UpdatedAt).HasColumnName("updated_at");
        builder.Property(j => j.StartedAt).HasColumnName("started_at");
        builder.Property(j => j.CompletedAt).HasColumnName("completed_at");
        builder.Property(j => j.FailedAt).HasColumnName("failed_at");
        builder.Property(j => j.DeletedAt).HasColumnName("deleted_at");

        builder.HasOne(j => j.User).WithMany().HasForeignKey(j => j.UserId);
        builder.HasMany(j => j.Events).WithOne().HasForeignKey(e => e.JobId);

        builder.HasIndex(j => new { j.AudioFileId, j.CreatedAt })
            .HasDatabaseName("jobs_audio_file_id_idx")
            .HasFilter("deleted_at IS NULL");

        builder.HasIndex(j => new { j.AudioFileId, j.Type })
            .HasDatabaseName("jobs_no_duplicate_active_idx")
            .HasFilter("status IN ('Pending', 'InProgress') AND deleted_at IS NULL")
            .IsUnique();
    }
}

public class JobEventConfiguration : IEntityTypeConfiguration<JobEvent>
{
    public void Configure(EntityTypeBuilder<JobEvent> builder)
    {
        builder.ToTable("job_events");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.FileId).HasColumnName("file_id");
        builder.Property(e => e.JobId).HasColumnName("job_id");
        builder.Property(e => e.EventType).HasColumnName("event_type").HasMaxLength(100).IsRequired();
        builder.Property(e => e.Worker).HasColumnName("worker").HasMaxLength(100);
        builder.Property(e => e.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.Property(e => e.CreatedAt).HasColumnName("created_at");
    }
}
