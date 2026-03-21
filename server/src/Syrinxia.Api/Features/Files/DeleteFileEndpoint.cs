using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Api.Security;

namespace Syrinxia.Api.Features.Files;

public sealed class DeleteFileRequest
{
    public Guid Id { get; init; }
}

public class DeleteFileEndpoint(AppDbContext db, ILogger<DeleteFileEndpoint> logger)
    : Endpoint<DeleteFileRequest, Results<NoContent, NotFound>>
{
    public override void Configure()
    {
        Delete("/files/{Id}");
        Tags("Files");
    }

    public override async Task<Results<NoContent, NotFound>> ExecuteAsync(DeleteFileRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var file = await db.AudioFiles
            .Where(f => f.Id == req.Id && f.UserId == userId && f.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (file is null) return TypedResults.NotFound();

        file.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        SecurityAuditLog.UploadDelete(logger, userId, req.Id);
        return TypedResults.NoContent();
    }
}
