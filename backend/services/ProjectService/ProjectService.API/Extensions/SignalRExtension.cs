using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProjectService.API.SignalR;
using StackExchange.Redis;

namespace ProjectService.API.Extensions;

public static class SignalRExtension
{
    public static IServiceCollection AddProjectSignalR(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnectionString = configuration.GetValue<string>("Redis:ConnectionString");

        var signalRBuilder = services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = true;
        });

        if (!string.IsNullOrEmpty(redisConnectionString))
        {
            signalRBuilder.AddStackExchangeRedis(redisConnectionString, options =>
            {
                options.Configuration.ChannelPrefix = "ProjectService";
            });
        }

        services.AddSingleton<ProjectService.API.SignalR.ICollaborationStateService>(sp =>
        {
            var mux = sp.GetService<StackExchange.Redis.IConnectionMultiplexer>();
            if (mux != null)
            {
                return new ProjectService.API.SignalR.RedisCollaborationStateService(mux);
            }
            return new ProjectService.API.SignalR.CollaborationStateService();
        });

        return services;
    }
}

