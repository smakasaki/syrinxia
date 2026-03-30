using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Amazon.S3.Model;
using NSubstitute;
using Shouldly;

namespace Syrinxia.Api.Tests.Integration.Files;

[Collection("Api")]
public class FilesEndpointsTests(ApiFactory factory)
{
    // ── GET /files — requires auth ────────────────────────────────────────────

    [Fact]
    public async Task ListFiles_Unauthenticated_Returns401()
    {
        var client = factory.CreateClient();
        var resp = await client.GetAsync("/files");
        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListFiles_Authenticated_ReturnsPagedResult()
    {
        var username = $"fl_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.GetAsync("/files");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("items").GetArrayLength().ShouldBeGreaterThanOrEqualTo(0);
        body.TryGetProperty("total", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ListFiles_ReturnsOnlyCurrentUsersFiles()
    {
        var usernameA = $"fla_{Guid.NewGuid():N}"[..20];
        var usernameB = $"flb_{Guid.NewGuid():N}"[..20];
        var (_, userIdA) = await factory.RegisterAndAuthenticateAsync(usernameA);
        var (clientB, _) = await factory.RegisterAndAuthenticateAsync(usernameB);

        await factory.SeedAudioFileAsync(userIdA);

        var respB = await clientB.GetAsync("/files");
        var bodyB = await respB.Content.ReadFromJsonAsync<JsonElement>();

        bodyB.GetProperty("items").GetArrayLength().ShouldBe(0);
    }

    // ── GET /files/{id} ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetFile_NonExistent_Returns404()
    {
        var username = $"gf_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        var resp = await client.GetAsync($"/files/{Guid.NewGuid()}");
        resp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFile_OwnFile_ReturnsDetail()
    {
        var username = $"gfo_{Guid.NewGuid():N}"[..20];
        var (client, userId) = await factory.RegisterAndAuthenticateAsync(username);

        var file = await factory.SeedAudioFileAsync(userId);

        var resp = await client.GetAsync($"/files/{file.Id}");

        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetString().ShouldBe(file.Id.ToString());
    }

    // ── POST /files — upload ──────────────────────────────────────────────────

    [Fact]
    public async Task UploadFile_ValidAudioFile_Returns201()
    {
        factory.S3.PutObjectAsync(Arg.Any<PutObjectRequest>(), Arg.Any<CancellationToken>())
            .Returns(new PutObjectResponse { HttpStatusCode = System.Net.HttpStatusCode.OK });

        var username = $"up_{Guid.NewGuid():N}"[..20];
        var (client, _) = await factory.RegisterAndAuthenticateAsync(username);

        using var content = new MultipartFormDataContent();
        var audioBytes = new byte[1024];
        content.Add(new ByteArrayContent(audioBytes) { Headers = { ContentType = new("audio/mpeg") } },
            "file", "test.mp3");

        var resp = await client.PostAsync("/files", content);

        resp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().ShouldBe("Analyzing");
    }

    [Fact]
    public async Task UploadFile_Unauthenticated_Returns401()
    {
        var client = factory.CreateClient();

        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([1, 2, 3]) { Headers = { ContentType = new("audio/mpeg") } },
            "file", "test.mp3");

        var resp = await client.PostAsync("/files", content);
        resp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
