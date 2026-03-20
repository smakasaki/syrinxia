using System.Security.Claims;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Syrinxia.Api.Domain;

namespace Syrinxia.Api.Features.Auth;

public class MeEndpoint(UserManager<ApplicationUser> userManager)
    : EndpointWithoutRequest<UserResponse>
{
    public override void Configure()
    {
        Get("/auth/me");
        Tags("Auth");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) { await Send.UnauthorizedAsync(ct); return; }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null || user.DeletedAt is not null) { await Send.UnauthorizedAsync(ct); return; }

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "User";

        await Send.OkAsync(new UserResponse(user.Id.ToString(), user.UserName!, role), ct);
    }
}
