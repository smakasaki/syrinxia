using Amazon.S3;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Messages;
using Testcontainers.PostgreSql;
using Wolverine;

namespace Syrinxia.Api.Tests;

/// <summary>
/// Shared WebApplicationFactory backed by a Testcontainers Postgres instance.
/// Registers NSubstitute stubs for IMessageBus (Wolverine) and IAmazonS3.
/// Wolverine itself is disabled via ASPNETCORE_ENVIRONMENT=Testing (see Program.cs).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:18.3-alpine")
        .Build();

    // Expose the S3 mock so individual tests can configure return values.
    public IAmazonS3 S3 { get; } = Substitute.For<IAmazonS3>();

    // Expose the bus mock so tests can verify message publishes.
    public IMessageBus Bus { get; } = Substitute.For<IMessageBus>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Signals Program.cs to skip UseWolverine — no RabbitMQ connection needed.
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _postgres.GetConnectionString(),
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // Stub the message bus — endpoints publish via IMessageBus; messages are captured not dispatched.
            services.AddScoped<IMessageBus>(_ => Bus);

            // Stub S3 — NSubstitute returns completed Tasks by default, which is enough
            // for endpoints that don't inspect the response (upload, etc.).
            services.AddSingleton<IAmazonS3>(_ => S3);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Trigger host creation and run EF Core migrations (same path as production startup).
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        // Seed the AnalyticsSnapshot singleton row if not already present.
        if (!await db.AnalyticsSnapshots.AnyAsync())
        {
            db.AnalyticsSnapshots.Add(new AnalyticsSnapshot { SnapshotAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
    }

    // IAsyncLifetime.DisposeAsync — cleans up Postgres container.
    // WebApplicationFactory (IDisposable) is disposed separately by xUnit.
    public new async Task DisposeAsync() => await _postgres.DisposeAsync();

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>Registers a user and returns an authenticated HttpClient together with the new user's id.
    /// The registration endpoint signs the user in, so no separate login is required.</summary>
    public async Task<(HttpClient Client, Guid UserId)> RegisterAndAuthenticateAsync(
        string username, string password = "Password1!")
    {
        var client = CreateClient();
        var userId = await AuthHelper.RegisterAsync(client, username, password);
        return (client, userId);
    }

    /// <summary>Registers a user, assigns the Admin role, then re-authenticates so the session cookie
    /// includes the Admin role claim.</summary>
    public async Task<(HttpClient Client, Guid UserId)> RegisterAndAuthenticateAsAdminAsync(
        string username, string password = "Password1!")
    {
        var (client, userId) = await RegisterAndAuthenticateAsync(username, password);

        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider
            .GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        await userManager.AddToRoleAsync(user!, "Admin");

        // Re-login so the new cookie reflects the Admin role claim.
        await AuthHelper.LoginAsync(client, username, password);

        return (client, userId);
    }
    public async Task<AudioFile> SeedAudioFileAsync(Guid userId, FileStatus status = FileStatus.Ready)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var file = new AudioFile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OriginalFilename = "test.mp3",
            InputS3Key = $"files/{Guid.NewGuid()}/original.mp3",
            FileSizeBytes = 1024,
            Status = status,
            WaveformDone = status == FileStatus.Ready,
            AnalysisDone = status == FileStatus.Ready,
            SpectrogramDone = status == FileStatus.Ready
        };

        db.AudioFiles.Add(file);
        await db.SaveChangesAsync();
        return file;
    }
}

[CollectionDefinition("Api")]
public class ApiCollectionDefinition : ICollectionFixture<ApiFactory> { }
