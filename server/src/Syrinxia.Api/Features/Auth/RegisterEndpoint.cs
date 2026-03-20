using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Security;

namespace Syrinxia.Api.Features.Auth;

public class RegisterEndpoint(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<RegisterEndpoint> logger)
    : Endpoint<RegisterRequest, UserResponse>
{
    public override void Configure()
    {
        Post("/auth/register");
        AllowAnonymous();
        Tags("Auth");
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        if (req.Username.Length < 3 || req.Username.Length > 100)
            ThrowError(r => r.Username, "Username must be between 3 and 100 characters.");

        if (req.Password.Length < 8)
            ThrowError(r => r.Password, "Password must be at least 8 characters.");

        var user = new ApplicationUser { UserName = req.Username };
        var result = await userManager.CreateAsync(user, req.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                AddError(error.Description);

            // Duplicate username → 409
            if (result.Errors.Any(e => e.Code is "DuplicateUserName"))
            {
                await Send.ErrorsAsync(409, ct);
                return;
            }

            await Send.ErrorsAsync(400, ct);
            return;
        }

        await userManager.AddToRoleAsync(user, "User");
        await signInManager.SignInAsync(user, isPersistent: true);

        SecurityAuditLog.UserCreated(logger, user.Id.ToString(), user.UserName!);
        await Send.OkAsync(new UserResponse(user.Id.ToString(), user.UserName!, "User"), ct);
    }
}
