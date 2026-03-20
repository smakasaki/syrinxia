namespace Syrinxia.Api.Features.Auth;

public record RegisterRequest(string Username, string Password);
public record LoginRequest(string Username, string Password);
public record UserResponse(string Id, string Username, string Role);
