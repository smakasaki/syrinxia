using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace Syrinxia.Api.Tests.Integration.Auth;

[Collection("Api")]
public class AuthEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    // ── Register ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_ValidRequest_Returns200WithUserData()
    {
        var username = $"user_{Guid.NewGuid():N}"[..20];

        var resp = await _client.PostAsJsonAsync("/auth/register", new
        {
            username,
            password = "Password1!"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("username").GetString().ShouldBe(username);
        body.GetProperty("id").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Register_DuplicateUsername_Returns409()
    {
        var username = $"dup_{Guid.NewGuid():N}"[..20];
        await AuthHelper.RegisterAsync(_client, username);

        var resp = await _client.PostAsJsonAsync("/auth/register", new
        {
            username,
            password = "Password1!"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("ab", "Password1!")]          // username too short
    [InlineData("validuser", "short")]         // password too short
    [InlineData("", "Password1!")]             // empty username
    [InlineData("validuser", "")]              // empty password
    public async Task Register_InvalidInput_Returns400(string username, string password)
    {
        var resp = await _client.PostAsJsonAsync("/auth/register", new { username, password });
        resp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithUserData()
    {
        var username = $"login_{Guid.NewGuid():N}"[..20];
        await AuthHelper.RegisterAsync(_client, username);

        var resp = await _client.PostAsJsonAsync("/auth/login", new
        {
            username,
            password = "Password1!"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetString().ShouldNotBeNullOrEmpty();
        body.GetProperty("username").GetString().ShouldBe(username);
        body.GetProperty("role").GetString().ShouldBe("User");
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var username = $"auth_{Guid.NewGuid():N}"[..20];
        await AuthHelper.RegisterAsync(_client, username);

        var resp = await _client.PostAsJsonAsync("/auth/login", new
        {
            username,
            password = "WrongPassword!"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_UnknownUser_Returns401()
    {
        var resp = await _client.PostAsJsonAsync("/auth/login", new
        {
            username = "nobody_exists_here",
            password = "Password1!"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("", "Password1!")]
    [InlineData("validuser", "")]
    public async Task Login_EmptyFields_Returns401(string username, string password)
    {
        var resp = await _client.PostAsJsonAsync("/auth/login", new { username, password });
        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
