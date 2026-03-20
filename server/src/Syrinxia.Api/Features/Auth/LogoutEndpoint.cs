using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Security;

namespace Syrinxia.Api.Features.Auth;

public class LogoutEndpoint(SignInManager<ApplicationUser> signInManager, ILogger<LogoutEndpoint> logger)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/auth/logout");
        AllowAnonymous();
        Tags("Auth");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        await signInManager.SignOutAsync();

        if (userId is not null)
            SecurityAuditLog.SessionLogout(logger, userId);

        await Send.NoContentAsync(ct);
    }
}
