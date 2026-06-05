using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddRabbitMQMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitSection = configuration is IConfigurationSection section &&
                            string.Equals(section.Key, RabbitMQOptions.SectionName, StringComparison.OrdinalIgnoreCase)
            ? section
            : configuration.GetSection(RabbitMQOptions.SectionName);

        services.Configure<RabbitMQOptions>(rabbitSection);

        services.AddSingleton<IEventPublisher, RabbitMQEventPublisher>();

        services.AddSingleton<IEventConsumerRegistry, EventConsumerRegistry>();

        services.AddSingleton<IEventFactory, EventFactory>();

        return services;
    }

    public static IServiceCollection AddEventConsumer(
        this IServiceCollection services,
        string queueName,
        string serviceName,
        string exchange,
        string routingKeyPattern)
    {
        services.AddSingleton<IHostedService>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RabbitMQOptions>>();
            var registry = sp.GetRequiredService<IEventConsumerRegistry>();
            var scopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
            var logger = sp.GetRequiredService<ILogger<RabbitMQEventConsumer>>();

            return new RabbitMQEventConsumer(
                options,
                registry,
                scopeFactory,
                logger,
                queueName,
                serviceName,
                exchange,
                routingKeyPattern);
        });

        return services;
    }

    public static IServiceCollection AddEventConsumer(
        this IServiceCollection services,
        QueueConfiguration config)
    {
        return services.AddEventConsumer(
            config.QueueName,
            config.ServiceName,
            config.Exchange,
            config.RoutingKeyPattern);
    }

    public static IServiceCollection RegisterEventHandler<T>(
        this IServiceCollection services,
        string eventType,
        Func<EventEnvelope, CancellationToken, Task> handler) where T : IEvent
    {
        services.AddSingleton(serviceProvider =>
        {
            var registry = serviceProvider.GetRequiredService<IEventConsumerRegistry>();
            registry.RegisterHandler<T>(eventType, handler);
            return registry;
        });

        return services;
    }
}

