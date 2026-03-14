using IdentityService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace IdentityService.API.Extensions
{
    public static class DatabaseExtension
    {
        public static void AddDb(this WebApplicationBuilder builder)
        {
            builder.Services.AddDbContext<IdentityServiceDbContext>(options =>
            {
                options.UseNpgsql(builder.Configuration.GetConnectionString(nameof(IdentityServiceDbContext)));
            });

            builder.Services.AddSingleton<IConnectionMultiplexer>(cm =>
               ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")));
        }
    }
}
