using Syrinxia.Contracts;

namespace Syrinxia.Api.Configurations;

public static class OptionConfigs
{
    public static IServiceCollection AddOptionConfigs(
        this IServiceCollection services,
        IConfiguration configuration,
        WebApplicationBuilder builder)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection("DatabaseOptions"));
        services.Configure<S3Options>(configuration.GetSection(S3Options.SectionName));

        return services;
    }
}
