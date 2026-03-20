using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Syrinxia.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        private static readonly string[] AnalyticsSnapshotColumns = ["lock", "avg_analysis_duration_ms", "avg_audio_duration_sec", "avg_normalize_duration_ms", "avg_spectrogram_duration_ms", "avg_transcode_duration_ms", "avg_waveform_duration_ms", "cancelled_jobs", "completed_jobs", "failed_files", "failed_jobs", "jobs_by_codec", "jobs_by_type", "ready_files", "snapshot_at", "total_files", "total_jobs"];
        private static readonly string[] AudioFileStatusColumns = ["user_id", "status", "created_at"];
        private static readonly string[] JobsAudioFileIdColumns = ["audio_file_id", "created_at"];
        private static readonly string[] JobsDuplicateColumns = ["audio_file_id", "type"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "analytics_snapshots",
                columns: table => new
                {
                    @lock = table.Column<bool>(name: "lock", type: "boolean", nullable: false),
                    total_files = table.Column<long>(type: "bigint", nullable: false),
                    ready_files = table.Column<long>(type: "bigint", nullable: false),
                    failed_files = table.Column<long>(type: "bigint", nullable: false),
                    total_jobs = table.Column<long>(type: "bigint", nullable: false),
                    completed_jobs = table.Column<long>(type: "bigint", nullable: false),
                    failed_jobs = table.Column<long>(type: "bigint", nullable: false),
                    cancelled_jobs = table.Column<long>(type: "bigint", nullable: false),
                    avg_waveform_duration_ms = table.Column<double>(type: "double precision", nullable: false),
                    avg_analysis_duration_ms = table.Column<double>(type: "double precision", nullable: false),
                    avg_spectrogram_duration_ms = table.Column<double>(type: "double precision", nullable: false),
                    avg_transcode_duration_ms = table.Column<double>(type: "double precision", nullable: false),
                    avg_normalize_duration_ms = table.Column<double>(type: "double precision", nullable: false),
                    jobs_by_codec = table.Column<string>(type: "jsonb", nullable: false),
                    jobs_by_type = table.Column<string>(type: "jsonb", nullable: false),
                    avg_audio_duration_sec = table.Column<double>(type: "double precision", nullable: false),
                    snapshot_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analytics_snapshots", x => x.@lock);
                });

            migrationBuilder.CreateTable(
                name: "dead_letter_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    queue = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    routing_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dead_letter_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "audio_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    original_filename = table.Column<string>(type: "text", nullable: false),
                    input_s3_key = table.Column<string>(type: "text", nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    waveform_done = table.Column<bool>(type: "boolean", nullable: false),
                    analysis_done = table.Column<bool>(type: "boolean", nullable: false),
                    spectrogram_done = table.Column<bool>(type: "boolean", nullable: false),
                    peaks = table.Column<string>(type: "jsonb", nullable: true),
                    duration_sec = table.Column<double>(type: "double precision", nullable: true),
                    sample_rate = table.Column<int>(type: "integer", nullable: true),
                    channels = table.Column<int>(type: "integer", nullable: true),
                    bitrate = table.Column<int>(type: "integer", nullable: true),
                    codec = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    loudness_lufs = table.Column<double>(type: "double precision", nullable: true),
                    true_peak_db = table.Column<double>(type: "double precision", nullable: true),
                    lra = table.Column<double>(type: "double precision", nullable: true),
                    mean_volume_db = table.Column<double>(type: "double precision", nullable: true),
                    max_volume_db = table.Column<double>(type: "double precision", nullable: true),
                    spectrogram_s3_key = table.Column<string>(type: "text", nullable: true),
                    waveform_duration_ms = table.Column<long>(type: "bigint", nullable: true),
                    analysis_duration_ms = table.Column<long>(type: "bigint", nullable: true),
                    spectrogram_duration_ms = table.Column<long>(type: "bigint", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    peaks_count = table.Column<int>(type: "integer", nullable: true, computedColumnSql: "jsonb_array_length(peaks)", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audio_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_audio_files_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    audio_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    @params = table.Column<string>(name: "params", type: "jsonb", nullable: false),
                    output_s3_key = table.Column<string>(type: "text", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_jobs_audio_files_audio_file_id",
                        column: x => x.audio_file_id,
                        principalTable: "audio_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_jobs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    worker = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    payload = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_job_events_jobs_job_id",
                        column: x => x.job_id,
                        principalTable: "jobs",
                        principalColumn: "id");
                });

            migrationBuilder.InsertData(
                table: "analytics_snapshots",
                columns: AnalyticsSnapshotColumns,
                values: new object[] { true, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0L, 0L, 0L, 0L, "{}", "{}", 0L, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 0L, 0L });

            migrationBuilder.CreateIndex(
                name: "audio_files_user_status_idx",
                table: "audio_files",
                columns: AudioFileStatusColumns,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_audio_files_input_s3_key",
                table: "audio_files",
                column: "input_s3_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_events_job_id",
                table: "job_events",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "IX_jobs_user_id",
                table: "jobs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "jobs_audio_file_id_idx",
                table: "jobs",
                columns: JobsAudioFileIdColumns,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "jobs_no_duplicate_active_idx",
                table: "jobs",
                columns: JobsDuplicateColumns,
                unique: true,
                filter: "status IN ('Pending', 'InProgress') AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "users_username_active_idx",
                table: "users",
                column: "username",
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analytics_snapshots");

            migrationBuilder.DropTable(
                name: "dead_letter_messages");

            migrationBuilder.DropTable(
                name: "job_events");

            migrationBuilder.DropTable(
                name: "jobs");

            migrationBuilder.DropTable(
                name: "audio_files");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
