using IdentityService.Core.Abstractions.Services;
using IdentityService.Core.Constants;
using IdentityService.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.Infrastructure.Data
{
    public class Seeder : ISeeder
    {
        public async Task InitializeRolesAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IdentityServiceDbContext>();

            if (!await context.Roles.AnyAsync())
            {
                var roles = new[]
                {
                    new RoleEntity { Id = Guid.NewGuid(), Name = RolesConstants.AdminRole, Description = "Administrator role" },
                    new RoleEntity { Id = Guid.NewGuid(), Name = RolesConstants.UserRole, Description = "Regular user role" }
                };

                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();
            }
        }
    }
}
