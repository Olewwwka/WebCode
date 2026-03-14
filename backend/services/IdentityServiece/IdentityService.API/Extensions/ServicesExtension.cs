using IdentityService.Application.Mappers;
using IdentityService.Application.Services;
using IdentityService.Application.UseCases.CommandHandlers;
using IdentityService.Core.Abstractions.Repositories;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Infrastructure.Data;
using IdentityService.Core.Abstractions.Services;
using IdentityService.Infrastructure.Repositories;
using IdentityService.Infrastructure.Services;

namespace IdentityService.API.Extensions
{
    public static class ServicesExtension
    {
        public static void AddServices(this IServiceCollection services)
        {
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommandHandler).Assembly));
            services.AddAutoMapper(cfg =>
            {
                cfg.AddProfile<UserProfile>();
            });

            services.AddScoped<ISeeder, Seeder>();
            services.AddScoped<IFileService, FileService>();

            services.AddScoped<IUsersRepository, UsersRepository>();
            services.AddScoped<IRolesRepository, RolesRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IUserFriendRepository,  UserFriendRepository>();
            services.AddSingleton<IFriendsNotifier, IdentityService.API.Services.FriendsNotifier>();

            services.AddScoped<IAccessTokenService, AccessTokenService>();
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();
        }
    }
}
