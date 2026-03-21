using Amazon.S3;
using Amazon.S3.Model;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Syrinxia.Api.Configurations;
using Syrinxia.Api.Domain;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Contracts;

namespace Syrinxia.Api.Configurations;

public static partial class MiddlewareConfig
{
    [LoggerMessage(Level = LogLevel.Information, Message = "S3 CORS configured for bucket '{Bucket}'.")]
    private static partial void LogS3CorsConfigured(ILogger logger, string bucket);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to configure S3 CORS for bucket '{Bucket}'.")]
    private static partial void LogS3CorsFailed(ILogger logger, Exception ex, string bucket);

    [LoggerMessage(Level = LogLevel.Warning, Message = "DROPPING database for fresh start (DatabaseOptions:RecreateOnStartup = true)...")]
    private static partial void LogDroppingDatabase(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying database migrations...")]
    private static partial void LogApplyingMigrations(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied successfully.")]
    private static partial void LogMigrationsApplied(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "An error occurred applying migrations: {Message}")]
    private static partial void LogMigrationsError(ILogger logger, Exception ex, string message);

    public static async Task<IApplicationBuilder> UseAppMiddlewareAndSeedDatabase(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseDefaultExceptionHandler();
            app.UseHsts();
        }

        await ApplyMigrations(app);
        await SeedRolesAsync(app);
        await ConfigureS3Cors(app);

        return app;
    }

    static async Task SeedRolesAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var roleName in new[] { "User", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }
    }

    static async Task ConfigureS3Cors(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var s3 = scope.ServiceProvider.GetRequiredService<IAmazonS3>();
        var s3Options = scope.ServiceProvider.GetRequiredService<IOptions<S3Options>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        var bucket = s3Options.Bucket;
        try
        {
            await s3.PutCORSConfigurationAsync(new PutCORSConfigurationRequest
            {
                BucketName = bucket,
                Configuration = new CORSConfiguration
                {
                    Rules =
                    [
                        new CORSRule
                        {
                            AllowedOrigins = ["*"],
                            AllowedMethods = ["GET", "HEAD"],
                            AllowedHeaders = ["*"],
                            MaxAgeSeconds = 3600
                        }
                    ]
                }
            });
            LogS3CorsConfigured(logger, bucket);
        }
        catch (Exception ex)
        {
            LogS3CorsFailed(logger, ex, bucket);
        }
    }

    static async Task ApplyMigrations(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<Program>>();

        try
        {
            var context = services.GetRequiredService<AppDbContext>();
            var dbOptions = services.GetService<IOptions<DatabaseOptions>>()?.Value;

            if (app.Environment.IsDevelopment() && dbOptions?.RecreateOnStartup == true)
            {
                LogDroppingDatabase(logger);
                await context.Database.EnsureDeletedAsync();
            }

            LogApplyingMigrations(logger);
            await context.Database.MigrateAsync();
            LogMigrationsApplied(logger);
        }
        catch (Exception ex)
        {
            LogMigrationsError(logger, ex, ex.Message);
            throw;
        }
    }
}
