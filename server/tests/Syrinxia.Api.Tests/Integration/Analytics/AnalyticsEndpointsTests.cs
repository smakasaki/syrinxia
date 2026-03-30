using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace Syrinxia.Api.Tests.Integration.Analytics;

[Collection("Api")]
public class AnalyticsEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task GetAnalytics_Unauthenticated_Returns401()
    {
        var resp = await factory.CreateClient().GetAsync("/analytics");
        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAnalytics_AuthenticatedUser_Returns403()
    {
        var username = $"an_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.GetAsync("/analytics");

        resp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAnalytics_Admin_Returns200WithSnapshot()
    {
        var username = $"an_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsAdminAsync(username);

        var resp = await client.GetAsync("/analytics");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();

        body.GetProperty("totalFiles").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        body.GetProperty("totalJobs").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        body.GetProperty("completedJobs").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        body.GetProperty("failedJobs").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        body.TryGetProperty("snapshotAt", out _).ShouldBeTrue();
    }
}
