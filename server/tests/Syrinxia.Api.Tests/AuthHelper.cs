using System.Net.Http.Json;
using System.Text.Json;

namespace Syrinxia.Api.Tests;

internal static class AuthHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    /// <summary>Registers a user; returns the new user's id. The client's cookie jar is updated automatically.</summary>
    internal static async Task<Guid> RegisterAsync(HttpClient client, string username, string password = "Password1!")
    {
        var resp = await client.PostAsJsonAsync("/auth/register", new { username, password });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        return Guid.Parse(body.GetProperty("id").GetString()!);
    }

    /// <summary>Logs in with existing credentials; returns the user's id. The client's cookie jar is updated automatically.</summary>
    internal static async Task<Guid> LoginAsync(HttpClient client, string username, string password = "Password1!")
    {
        var resp = await client.PostAsJsonAsync("/auth/login", new { username, password });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>(JsonOpts);
        return Guid.Parse(body.GetProperty("id").GetString()!);
    }
}
