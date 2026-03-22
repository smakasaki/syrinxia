using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Syrinxia.Workers.Data;
using Syrinxia.Workers.Domain;
using System.Text.Json;

namespace Syrinxia.Workers.Handlers;

public partial class AnalyticsSnapshotHandler(
    WorkersDbContext db,
    ILogger<AnalyticsSnapshotHandler> logger)
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Refreshing analytics snapshot")]
    private static partial void LogRefreshing(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Analytics snapshot updated: {TotalFiles} files, {TotalJobs} jobs")]
    private static partial void LogDone(ILogger logger, long totalFiles, long totalJobs);

    public async Task Handle(RefreshAnalyticsCommand _, CancellationToken ct)
    {
        LogRefreshing(logger);

        var fileStats = await db.AudioFiles
            .Where(f => f.DeletedAt == null)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Ready = g.Count(f => f.Status == FileStatus.Ready),
                Failed = g.Count(f => f.Status == FileStatus.Failed),
                AvgWaveformMs = g.Average(f => f.WaveformDurationMs) ?? 0.0,
                AvgAnalysisMs = g.Average(f => f.AnalysisDurationMs) ?? 0.0,
                AvgSpectrogramMs = g.Average(f => f.SpectrogramDurationMs) ?? 0.0,
                AvgDurationSec = g.Average(f => f.DurationSec) ?? 0.0,
            })
            .FirstOrDefaultAsync(ct);

        var jobStats = await db.Jobs
            .Where(j => j.DeletedAt == null)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Completed = g.Count(j => j.Status == JobStatus.Completed),
                Failed = g.Count(j => j.Status == JobStatus.Failed),
                Cancelled = g.Count(j => j.Status == JobStatus.Cancelled),
            })
            .FirstOrDefaultAsync(ct);

        var codecCounts = (await db.AudioFiles
            .Where(f => f.DeletedAt == null && f.Codec != null)
            .GroupBy(f => f.Codec!)
            .Select(g => new { Codec = g.Key, Count = g.Count() })
            .ToListAsync(ct))
            .ToDictionary(x => x.Codec, x => x.Count);

        var typeCounts = (await db.Jobs
            .Where(j => j.DeletedAt == null)
            .GroupBy(j => j.Type)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync(ct))
            .ToDictionary(x => x.Type.ToString(), x => x.Count);

        var transcodeAvg = await GetJobTypeAvgMsAsync(JobType.Transcode, ct);
        var normalizeAvg = await GetJobTypeAvgMsAsync(JobType.Normalize, ct);

        var snapshot = await db.AnalyticsSnapshots.FirstOrDefaultAsync(ct);
        if (snapshot is null)
        {
            snapshot = new AnalyticsSnapshot { Lock = true };
            db.AnalyticsSnapshots.Add(snapshot);
        }

        snapshot.TotalFiles = fileStats?.Total ?? 0;
        snapshot.ReadyFiles = fileStats?.Ready ?? 0;
        snapshot.FailedFiles = fileStats?.Failed ?? 0;
        snapshot.TotalJobs = jobStats?.Total ?? 0;
        snapshot.CompletedJobs = jobStats?.Completed ?? 0;
        snapshot.FailedJobs = jobStats?.Failed ?? 0;
        snapshot.CancelledJobs = jobStats?.Cancelled ?? 0;
        snapshot.AvgWaveformDurationMs = fileStats?.AvgWaveformMs ?? 0;
        snapshot.AvgAnalysisDurationMs = fileStats?.AvgAnalysisMs ?? 0;
        snapshot.AvgSpectrogramDurationMs = fileStats?.AvgSpectrogramMs ?? 0;
        snapshot.AvgTranscodeDurationMs = transcodeAvg;
        snapshot.AvgNormalizeDurationMs = normalizeAvg;
        snapshot.JobsByCodec = JsonSerializer.Serialize(codecCounts);
        snapshot.JobsByType = JsonSerializer.Serialize(typeCounts);
        snapshot.AvgAudioDurationSec = fileStats?.AvgDurationSec ?? 0;
        snapshot.SnapshotAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        LogDone(logger, snapshot.TotalFiles, snapshot.TotalJobs);
    }

    private async Task<double> GetJobTypeAvgMsAsync(JobType type, CancellationToken ct)
    {
        var times = await db.Jobs
            .Where(j => j.DeletedAt == null
                     && j.Type == type
                     && j.Status == JobStatus.Completed
                     && j.StartedAt.HasValue
                     && j.CompletedAt.HasValue)
            .Select(j => new { j.StartedAt, j.CompletedAt })
            .ToListAsync(ct);

        return times.Count > 0
            ? times.Average(j => (j.CompletedAt!.Value - j.StartedAt!.Value).TotalMilliseconds)
            : 0.0;
    }
}
