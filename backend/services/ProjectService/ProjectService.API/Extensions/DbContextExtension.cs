using Microsoft.EntityFrameworkCore;
using ProjectService.Infrastructure;

namespace ProjectService.API.Extensions
{
    public static class DbContextExtension
    {
        public static IServiceCollection AddProjectServiceDbContext(
            this IServiceCollection services,
            IConfiguration configuration,
            IHostEnvironment environment)
        {
            var connectionString = configuration.GetConnectionString("ProjectServiceDb")
                ?? throw new InvalidOperationException("Connection string 'ProjectServiceDb' not found.");

            services.AddDbContext<ProjectServiceDbContext>(options =>
            {
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(ProjectServiceDbContext).Assembly.FullName);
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
}
