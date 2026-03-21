using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Syrinxia.Api.Infrastructure.Data;
using Syrinxia.Contracts;

namespace Syrinxia.Api.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        ConfigurationManager config)
    {
        var connectionString = config.GetConnectionString("Default");
        Guard.Against.Null(connectionString,
            message: "ConnectionStrings:Default is required. Set it in appsettings.json or environment variables.");

        services.AddDbContext<AppDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")!)
                   .AddInterceptors(new UpdatedAtInterceptor()));

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<S3Options>>().Value;
            Amazon.AWSConfigsS3.UseSignatureVersion4 = true;
            return new AmazonS3Client(opts.AccessKey, opts.SecretKey, new AmazonS3Config
            {
                ServiceURL = opts.Endpoint,
                ForcePathStyle = true,
                UseHttp = opts.Endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase),
                AuthenticationRegion = opts.Region
            });
        });

        services.AddKeyedSingleton<IAmazonS3>("presign", (sp, _) =>
        {
            var opts = sp.GetRequiredService<IOptions<S3Options>>().Value;
            var publicEndpoint = string.IsNullOrEmpty(opts.PublicEndpoint) ? opts.Endpoint : opts.PublicEndpoint;
            return new AmazonS3Client(opts.AccessKey, opts.SecretKey, new AmazonS3Config
            {
                ServiceURL = publicEndpoint,
                ForcePathStyle = true,
                UseHttp = publicEndpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase),
                AuthenticationRegion = opts.Region
            });
        });

        services.AddSingleton<IS3PresignService, S3PresignService>();

        return services;
    }
}
