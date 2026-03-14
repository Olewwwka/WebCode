using FileService.Infrastructure.Services;

namespace FileService.API.Extensions;

public static class MinIOExtension
{
    public static IServiceCollection AddMinIO(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MinIOOptions>(configuration.GetSection(MinIOOptions.SectionName));
        return services;
    }
}


