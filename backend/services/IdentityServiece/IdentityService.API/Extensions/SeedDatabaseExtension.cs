using IdentityService.Core.Abstractions.Services;

namespace IdentityService.API.Extensions
{
    public static class SeedDatabaseExtension
    {
        public async static void SeedDatabase(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();

            var initializer = scope.ServiceProvider.GetRequiredService<ISeeder>();

            await initializer.InitializeRolesAsync(app.Services);
        }
    }
}
