using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Analytics;

public sealed class AnalyticsDto
{
    public long TotalFiles { get; init; }
    public long ReadyFiles { get; init; }
    public long FailedFiles { get; init; }
    public long TotalJobs { get; init; }
    public long CompletedJobs { get; init; }
    public long FailedJobs { get; init; }
    public long CancelledJobs { get; init; }
    public double AvgWaveformDurationMs { get; init; }
    public double AvgAnalysisDurationMs { get; init; }
    public double AvgSpectrogramDurationMs { get; init; }
    public double AvgTranscodeDurationMs { get; init; }
    public double AvgNormalizeDurationMs { get; init; }
    public string JobsByCodec { get; init; } = "{}";
    public string JobsByType { get; init; } = "{}";
    public double AvgAudioDurationSec { get; init; }
    public DateTimeOffset SnapshotAt { get; init; }
}

public class GetAnalyticsEndpoint(AppDbContext db) : EndpointWithoutRequest<Ok<AnalyticsDto>>
{
    public override void Configure()
    {
        Get("/analytics");
        Roles("Admin");
        Tags("Analytics");
    }

    public override async Task<Ok<AnalyticsDto>> ExecuteAsync(CancellationToken ct)
    {
        var snapshot = await db.AnalyticsSnapshots.FirstOrDefaultAsync(ct) ?? new AnalyticsSnapshot();

        return TypedResults.Ok(new AnalyticsDto
        {
            TotalFiles = snapshot.TotalFiles,
            ReadyFiles = snapshot.ReadyFiles,
            FailedFiles = snapshot.FailedFiles,
            TotalJobs = snapshot.TotalJobs,
            CompletedJobs = snapshot.CompletedJobs,
            FailedJobs = snapshot.FailedJobs,
            CancelledJobs = snapshot.CancelledJobs,
            AvgWaveformDurationMs = snapshot.AvgWaveformDurationMs,
            AvgAnalysisDurationMs = snapshot.AvgAnalysisDurationMs,
            AvgSpectrogramDurationMs = snapshot.AvgSpectrogramDurationMs,
            AvgTranscodeDurationMs = snapshot.AvgTranscodeDurationMs,
            AvgNormalizeDurationMs = snapshot.AvgNormalizeDurationMs,
            JobsByCodec = snapshot.JobsByCodec,
            JobsByType = snapshot.JobsByType,
            AvgAudioDurationSec = snapshot.AvgAudioDurationSec,
            SnapshotAt = snapshot.SnapshotAt
        });
    }
}
