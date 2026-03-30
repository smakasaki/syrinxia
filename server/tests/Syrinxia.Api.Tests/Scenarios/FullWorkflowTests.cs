using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Amazon.S3.Model;
using NSubstitute;
using Shouldly;

namespace Syrinxia.Api.Tests.Scenarios;

/// <summary>
/// End-to-end scenario: register → login → upload → list → create job → get job → cancel → check analytics.
/// S3 is stubbed; Wolverine/RabbitMQ are replaced by a NSubstitute IMessageBus stub.
/// Auth is cookie-based; the HttpClient's cookie jar is managed automatically.
/// </summary>
[Collection("Api")]
public class FullWorkflowTests(ApiFactory factory)
{
    [Fact]
    public async Task FullAudioWorkflow_RegisterToJobCancellation_Succeeds()
    {
        // ── Arrange: S3 upload returns OK ────────────────────────────────────
        factory.S3.PutObjectAsync(Arg.Any<PutObjectRequest>(), Arg.Any<CancellationToken>())
            .Returns(new PutObjectResponse { HttpStatusCode = HttpStatusCode.OK });

        var username = $"e2e_{Guid.NewGuid():N}"[..20];
        var client = factory.CreateClient();

        // ── Step 1: Register ──────────────────────────────────────────────────
        var registerResp = await client.PostAsJsonAsync("/auth/register", new
        {
            username,
            password = "E2ePassword1!"
        });
        registerResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var registerBody = await registerResp.Content.ReadFromJsonAsync<JsonElement>();
        var userId = registerBody.GetProperty("id").GetString()!;
        userId.ShouldNotBeNullOrWhiteSpace();
        // Registration signs the user in — no separate login needed.

        // ── Step 2: Login — verifies credentials and refreshes session ────────
        var loginResp = await client.PostAsJsonAsync("/auth/login", new
        {
            username,
            password = "E2ePassword1!"
        });
        loginResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var loginBody = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        loginBody.GetProperty("id").GetString().ShouldBe(userId);
        loginBody.GetProperty("username").GetString().ShouldBe(username);
        loginBody.GetProperty("role").GetString().ShouldBe("User");

        // ── Step 3: Upload audio file ─────────────────────────────────────────
        using var formContent = new MultipartFormDataContent();
        var fakeAudioBytes = new byte[2048];
        formContent.Add(
            new ByteArrayContent(fakeAudioBytes) { Headers = { ContentType = new("audio/mpeg") } },
            "file", "song.mp3");

        var uploadResp = await client.PostAsync("/files", formContent);
        uploadResp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var uploadBody = await uploadResp.Content.ReadFromJsonAsync<JsonElement>();
        var fileId = uploadBody.GetProperty("id").GetString()!;
        uploadBody.GetProperty("status").GetString().ShouldBe("Analyzing");

        // ── Step 4: List files — file appears in user's list ──────────────────
        var listResp = await client.GetAsync("/files");
        listResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var listBody = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        listBody.GetProperty("total").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        listBody.GetProperty("items").EnumerateArray()
            .ShouldContain(item => item.GetProperty("id").GetString() == fileId);

        // ── Step 5: Create a Transcode job ────────────────────────────────────
        var createJobResp = await client.PostAsJsonAsync($"/files/{fileId}/jobs", new
        {
            type = "Transcode",
            @params = new { format = "mp3", bitrate = "320k" }
        });
        createJobResp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var jobBody = await createJobResp.Content.ReadFromJsonAsync<JsonElement>();
        var jobId = jobBody.GetProperty("id").GetString()!;
        jobBody.GetProperty("status").GetString().ShouldBe("Pending");
        jobBody.GetProperty("type").GetString().ShouldBe("Transcode");

        // ── Step 6: Get job — still Pending (workers not running in tests) ────
        var getJobResp = await client.GetAsync($"/jobs/{jobId}");
        getJobResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var getJobBody = await getJobResp.Content.ReadFromJsonAsync<JsonElement>();
        getJobBody.GetProperty("id").GetString().ShouldBe(jobId);
        getJobBody.GetProperty("status").GetString().ShouldBe("Pending");

        // ── Step 7: Cancel the job ────────────────────────────────────────────
        var cancelResp = await client.DeleteAsync($"/jobs/{jobId}");
        cancelResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cancelBody = await cancelResp.Content.ReadFromJsonAsync<JsonElement>();
        cancelBody.GetProperty("status").GetString().ShouldBe("Cancelled");

        // ── Step 8: Verify cancellation persisted ─────────────────────────────
        var afterCancelResp = await client.GetAsync($"/jobs/{jobId}");
        var afterCancelBody = await afterCancelResp.Content.ReadFromJsonAsync<JsonElement>();
        afterCancelBody.GetProperty("status").GetString().ShouldBe("Cancelled");

        // ── Step 9: Analytics endpoint responds with all metric fields (Admin only) ──
        var adminUsername = $"adm_{Guid.NewGuid():N}"[..20];
        var (adminClient, _) = await factory.RegisterAndAuthenticateAsAdminAsync(adminUsername);
        var analyticsResp = await adminClient.GetAsync("/analytics");
        analyticsResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var analytics = await analyticsResp.Content.ReadFromJsonAsync<JsonElement>();
        analytics.GetProperty("totalFiles").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        analytics.GetProperty("totalJobs").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        analytics.GetProperty("cancelledJobs").GetInt64().ShouldBeGreaterThanOrEqualTo(0L);
        analytics.TryGetProperty("snapshotAt", out _).ShouldBeTrue();
    }
}
