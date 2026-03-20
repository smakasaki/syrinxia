using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Security;

namespace Syrinxia.Api.Features.Auth;

public class LoginEndpoint(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<LoginEndpoint> logger)
    : Endpoint<LoginRequest, UserResponse>
{
    public override void Configure()
    {
        Post("/auth/login");
        AllowAnonymous();
        Tags("Auth");
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var result = await signInManager.PasswordSignInAsync(
            req.Username,
            req.Password,
            isPersistent: true,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            SecurityAuditLog.LoginLock(logger, req.Username, "maxretries");
            ThrowError("Account is temporarily locked. Try again later.", 429);
        }

        if (!result.Succeeded)
        {
            SecurityAuditLog.LoginFail(logger, req.Username);
            ThrowError("Invalid username or password.", 401);
        }

        var user = await userManager.FindByNameAsync(req.Username);
        var roles = await userManager.GetRolesAsync(user!);
        var role = roles.FirstOrDefault() ?? "User";

        SecurityAuditLog.LoginSuccess(logger, user!.Id);
        await Send.OkAsync(new UserResponse(user!.Id.ToString(), user.UserName!, role), ct);
    }
}
