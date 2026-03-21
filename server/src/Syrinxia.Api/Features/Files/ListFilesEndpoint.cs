using System.Security.Claims;
using System.Text.Json;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Files;

public sealed class ListFilesRequest
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Constants.DefaultPageSize;
    public string? Status { get; init; }
    public string? Search { get; init; }
}

public sealed class AudioFileDto
{
    public Guid Id { get; init; }
    public string OriginalFilename { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public double? DurationSec { get; init; }
    public long? FileSizeBytes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public float[]? Peaks { get; init; }
}

public class ListFilesEndpoint(AppDbContext db)
    : Endpoint<ListFilesRequest, Ok<PagedResult<AudioFileDto>>>
{
    private const int PreviewPeakCount = 50;

    public override void Configure()
    {
        Get("/files");
        Tags("Files");
    }

    public override async Task<Ok<PagedResult<AudioFileDto>>> ExecuteAsync(ListFilesRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var pageSize = Math.Clamp(req.PageSize, 1, Constants.MaxPageSize);
        var page = Math.Max(1, req.Page);

        var query = db.AudioFiles
            .Where(f => f.UserId == userId && f.DeletedAt == null)
            .Where(f => req.Status == null || f.Status.ToString() == req.Status)
            .Where(f => req.Search == null || EF.Functions.ILike(f.OriginalFilename, $"%{req.Search}%"))
            .OrderByDescending(f => f.CreatedAt);

        var total = await query.CountAsync(ct);

        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new
            {
                f.Id,
                f.OriginalFilename,
                f.Status,
                f.DurationSec,
                f.FileSizeBytes,
                f.CreatedAt,
                f.Peaks,
            })
            .ToListAsync(ct);

        var items = rows.Select(f => new AudioFileDto
        {
            Id = f.Id,
            OriginalFilename = f.OriginalFilename,
            Status = f.Status.ToString(),
            DurationSec = f.DurationSec,
            FileSizeBytes = f.FileSizeBytes,
            CreatedAt = f.CreatedAt,
            Peaks = DownsamplePeaks(f.Peaks, PreviewPeakCount),
        }).ToList();

        return TypedResults.Ok(new PagedResult<AudioFileDto>(items, total, page, pageSize));
    }

    private static float[]? DownsamplePeaks(string? peaksJson, int targetCount)
    {
        if (peaksJson is null) return null;

        float[]? peaks;
        try { peaks = JsonSerializer.Deserialize<float[]>(peaksJson); }
        catch { return null; }

        if (peaks is null || peaks.Length == 0) return null;
        if (peaks.Length <= targetCount) return peaks;

        var step = (double)peaks.Length / targetCount;
        return Enumerable.Range(0, targetCount)
            .Select(i => peaks[(int)(i * step)])
            .ToArray();
    }
}
