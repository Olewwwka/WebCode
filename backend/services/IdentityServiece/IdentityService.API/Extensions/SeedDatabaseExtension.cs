using IdentityService.Core.Abstractions.Services;
using IdentityService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.API.Extensions
{
    public static class SeedDatabaseExtension
    {
        public static async Task SeedDatabaseAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var serviceProvider = scope.ServiceProvider;
            var dbContext = serviceProvider.GetRequiredService<IdentityServiceDbContext>();

            await dbContext.Database.MigrateAsync();

            var initializer = serviceProvider.GetRequiredService<ISeeder>();
            await initializer.InitializeRolesAsync(serviceProvider);
        }
    }
}
