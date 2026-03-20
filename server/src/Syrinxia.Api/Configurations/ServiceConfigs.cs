using Syrinxia.Api.Infrastructure;

namespace Syrinxia.Api.Configurations;

public static class ServiceConfigs
{
    public static IServiceCollection AddServiceConfigs(
        this IServiceCollection services,
        WebApplicationBuilder builder)
    {
        services.AddInfrastructureServices(builder.Configuration);

        return services;
    }
}
