using ChatService.BLL.Mappings;
using ChatService.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.BLL.Extensions;

public static class BllExtension
{
    public static IServiceCollection AddChatBll(this IServiceCollection services)
    {
        services.AddScoped<IChatApplicationService, ChatApplicationService>();
        services.AddSingleton<IPresenceTracker, PresenceTracker>();

        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<ChatMappingProfile>();
        });

        return services;
    }
}
