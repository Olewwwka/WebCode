using FileService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FileService.API.Extensions;

public static class DbContextExtension
{
    public static IServiceCollection AddFileServiceDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("FileServiceDb")
            ?? throw new InvalidOperationException("Connection string 'FileServiceDb' not found.");

        services.AddDbContext<FileServiceDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                
            });

            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.LogTo(Console.WriteLine, LogLevel.Information);
            }
        });

        return services;
    }
}


