using ChatService.DAL.Persistence;
using ChatService.DAL.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared.Infrastructure.Messaging;

namespace ChatService.DAL.Extensions;

public static class DalExtension
{
    public static IServiceCollection AddChatDal(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("ChatServiceDb")
            ?? throw new InvalidOperationException("Connection string 'ChatServiceDb' not found.");

        services.AddDbContext<ChatDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(ChatDbContext).Assembly.FullName);
            });

            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.LogTo(Console.WriteLine, LogLevel.Information);
            }
        });

        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IParticipantRepository, ParticipantRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        
        services.AddSingleton<IProcessedEventsRepository, ProcessedEventsRepository>();

        return services;
    }
}
