using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;

namespace Syrinxia.Api.Features.Admin;

public class ListDlqEndpoint(AppDbContext db) : EndpointWithoutRequest<Ok<List<DeadLetterMessage>>>
{
    public override void Configure()
    {
        Get("/admin/dlq");
        Roles("Admin");
        Tags("Admin");
    }

    public override async Task<Ok<List<DeadLetterMessage>>> ExecuteAsync(CancellationToken ct)
    {
        var messages = await db.DeadLetterMessages
            .OrderByDescending(m => m.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        return TypedResults.Ok(messages);
    }
}
