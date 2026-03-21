using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Features.Jobs;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Files;

public sealed class GetFileRequest
{
    public Guid Id { get; init; }
}

public sealed class AudioFileDetailDto
{
    public Guid Id { get; init; }
    public string OriginalFilename { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long? FileSizeBytes { get; init; }
    public double? DurationSec { get; init; }
    public int? SampleRate { get; init; }
    public int? Channels { get; init; }
    public int? Bitrate { get; init; }
    public string? Codec { get; init; }
    public double? LoudnessLufs { get; init; }
    public double? TruePeakDb { get; init; }
    public double? Lra { get; init; }
    public double? MeanVolumeDb { get; init; }
    public double? MaxVolumeDb { get; init; }
    public string? Peaks { get; init; }
    public bool WaveformDone { get; init; }
    public bool AnalysisDone { get; init; }
    public bool SpectrogramDone { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public IReadOnlyList<JobDto> Jobs { get; init; } = [];
}

public class GetFileEndpoint(AppDbContext db)
    : Endpoint<GetFileRequest, Results<Ok<AudioFileDetailDto>, NotFound>>
{
    public override void Configure()
    {
        Get("/files/{Id}");
        Tags("Files");
    }

    public override async Task<Results<Ok<AudioFileDetailDto>, NotFound>> ExecuteAsync(GetFileRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var file = await db.AudioFiles
            .Include(f => f.Jobs)
            .Where(f => f.Id == req.Id && f.UserId == userId && f.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (file is null) return TypedResults.NotFound();

        return TypedResults.Ok(new AudioFileDetailDto
        {
            Id = file.Id,
            OriginalFilename = file.OriginalFilename,
            Status = file.Status.ToString(),
            FileSizeBytes = file.FileSizeBytes,
            DurationSec = file.DurationSec,
            SampleRate = file.SampleRate,
            Channels = file.Channels,
            Bitrate = file.Bitrate,
            Codec = file.Codec,
            LoudnessLufs = file.LoudnessLufs,
            TruePeakDb = file.TruePeakDb,
            Lra = file.Lra,
            MeanVolumeDb = file.MeanVolumeDb,
            MaxVolumeDb = file.MaxVolumeDb,
            Peaks = file.Peaks,
            WaveformDone = file.WaveformDone,
            AnalysisDone = file.AnalysisDone,
            SpectrogramDone = file.SpectrogramDone,
            CreatedAt = file.CreatedAt,
            Jobs = [.. file.Jobs.Select(CreateJobEndpoint.ToDto)]
        });
    }
}
