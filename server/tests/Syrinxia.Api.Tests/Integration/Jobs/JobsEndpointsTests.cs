using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace Syrinxia.Api.Tests.Integration.Jobs;

[Collection("Api")]
public class JobsEndpointsTests(ApiFactory factory)
{
    // ── POST /files/{fileId}/jobs ─────────────────────────────────────────────

    [Fact]
    public async Task CreateJob_ValidTranscodeRequest_Returns201()
    {
        var username = $"cj_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);

        var resp = await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new
        {
            type = "Transcode",
            @params = new { format = "mp3", bitrate = "128k" }
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().ShouldBe("Pending");
        body.GetProperty("type").GetString().ShouldBe("Transcode");
    }

    [Fact]
    public async Task CreateJob_ValidNormalizeRequest_Returns201()
    {
        var username = $"njc_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);

        var resp = await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new
        {
            type = "Normalize",
            @params = new { target_lufs = -16.0, true_peak = -1.5 }
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().ShouldBe("Pending");
    }

    [Fact]
    public async Task CreateJob_NonExistentFile_Returns404()
    {
        var username = $"cjnf_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.PostAsJsonAsync($"/files/{Guid.NewGuid()}/jobs", new
        {
            type = "Transcode"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateJob_Unauthenticated_Returns401()
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync($"/files/{Guid.NewGuid()}/jobs", new { type = "Transcode" });
        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ── GET /jobs/{id} ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetJob_NonExistent_Returns404()
    {
        var username = $"gjne_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.GetAsync($"/jobs/{Guid.NewGuid()}");
        resp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetJob_ExistingJob_ReturnsDetails()
    {
        var username = $"gje_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);
        var createResp = await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new { type = "Transcode" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = created.GetProperty("id").GetString()!;

        var resp = await client.GetAsync($"/jobs/{jobId}");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetString().ShouldBe(jobId);
    }

    // ── DELETE /jobs/{id} — cancel ────────────────────────────────────────────

    [Fact]
    public async Task CancelJob_PendingJob_Returns200WithCancelledStatus()
    {
        var username = $"cancel_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);
        var createResp = await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new { type = "Transcode" });
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = created.GetProperty("id").GetString()!;

        var resp = await client.DeleteAsync($"/jobs/{jobId}");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().ShouldBe("Cancelled");
    }

    [Fact]
    public async Task CancelJob_NonExistent_Returns404()
    {
        var username = $"cjne_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.DeleteAsync($"/jobs/{Guid.NewGuid()}");
        resp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    // ── GET /files/{fileId}/jobs — list ──────────────────────────────────────

    [Fact]
    public async Task ListJobs_ForFile_ReturnsAllJobs()
    {
        var username = $"ljf_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);
        await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new { type = "Transcode" });
        await client.PostAsJsonAsync($"/files/{file.Id}/jobs", new { type = "Normalize" });

        var resp = await client.GetAsync($"/files/{file.Id}/jobs");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = await resp.Content.ReadFromJsonAsync<JsonElement>();
        items.GetArrayLength().ShouldBe(2);
    }
}
