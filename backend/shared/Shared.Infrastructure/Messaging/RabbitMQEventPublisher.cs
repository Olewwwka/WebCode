using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public class RabbitMQEventPublisher : IEventPublisher, IDisposable
{
    private IConnection? _connection;
    private IModel? _channel;
    private readonly ILogger<RabbitMQEventPublisher> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly Dictionary<string, string> _exchangeMapping;
    private readonly RabbitMQOptions _rabbitMqOptions;

    public RabbitMQEventPublisher(
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQEventPublisher> logger)
    {
        _logger = logger;
        _rabbitMqOptions = options.Value;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        _exchangeMapping = new Dictionary<string, string>
        {
            { EventTypes.ProjectCreated, Exchanges.ProjectEvents },
            { EventTypes.ProjectUpdated, Exchanges.ProjectEvents },
            { EventTypes.ProjectDeleted, Exchanges.ProjectEvents },
            { EventTypes.ProjectMemberAdded, Exchanges.ProjectEvents },
            { EventTypes.ProjectMemberRemoved, Exchanges.ProjectEvents },
            { EventTypes.ProjectMemberRoleChanged, Exchanges.ProjectEvents },
            { EventTypes.ProjectInvitationCreated, Exchanges.ProjectEvents },
            { EventTypes.ProjectInvitationAccepted, Exchanges.ProjectEvents },
            { EventTypes.ProjectInvitationDeclined, Exchanges.ProjectEvents },
            { EventTypes.ProjectBroadcastNotification, Exchanges.ProjectEvents },
            { EventTypes.ProjectFileAdded, Exchanges.FileEvents },
            { EventTypes.ProjectFileDeleted, Exchanges.FileEvents },
            { EventTypes.SubscriptionStarted, Exchanges.SubscriptionEvents },
            { EventTypes.SubscriptionEnded, Exchanges.SubscriptionEvents },
            { EventTypes.PaymentSuccess, Exchanges.SubscriptionEvents },
            { EventTypes.PaymentFailed, Exchanges.SubscriptionEvents },

            { EventTypes.ChatCreated, Exchanges.ChatEvents },
            { EventTypes.ChatDirectCreated, Exchanges.ChatEvents },
            { EventTypes.ChatMessageSent, Exchanges.ChatEvents },
            { EventTypes.ChatMessageDelivered, Exchanges.ChatEvents },
            { EventTypes.ChatMessageRead, Exchanges.ChatEvents },
            { EventTypes.ChatPresenceChanged, Exchanges.ChatEvents },
            { EventTypes.ChatMemberInvited, Exchanges.ChatEvents },
            { EventTypes.ChatMemberRemoved, Exchanges.ChatEvents },
            { EventTypes.ChatMessageMentioned, Exchanges.ChatEvents },
            { EventTypes.ChatThreadReply, Exchanges.ChatEvents },

            { EventTypes.FriendRequestSent, Exchanges.FriendEvents },
            { EventTypes.FriendRequestAccepted, Exchanges.FriendEvents },
            { EventTypes.FriendRequestDeclined, Exchanges.FriendEvents },
            { EventTypes.FriendRemoved, Exchanges.FriendEvents },

            { EventTypes.SystemAlert, Exchanges.NotificationEvents }
        };
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        return new ConnectionFactory
        {
            HostName = _rabbitMqOptions.HostName,
            Port = _rabbitMqOptions.Port,
            UserName = _rabbitMqOptions.UserName,
            Password = _rabbitMqOptions.Password,
            VirtualHost = _rabbitMqOptions.VirtualHost,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(_rabbitMqOptions.ConnectionTimeout),
            RequestedHeartbeat = TimeSpan.FromSeconds(_rabbitMqOptions.RequestedHeartbeat)
        };
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
        {
            return;
        }

        var attempt = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            attempt++;

            try
            {
                DisposeConnectionResources();

                var factory = CreateConnectionFactory();
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                InitializeExchanges();

                _logger.LogInformation(
                    "RabbitMQ publisher connected on attempt {Attempt}",
                    attempt);

                return;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(attempt * 2, 15));

                _logger.LogWarning(
                    ex,
                    "Failed to connect RabbitMQ publisher (attempt {Attempt}). Retrying in {DelaySeconds}s",
                    attempt,
                    delay.TotalSeconds);

                await Task.Delay(delay, cancellationToken);
            }
        }

        throw new OperationCanceledException(cancellationToken);
    }

    private void InitializeExchanges()
    {
        var channel = _channel ?? throw new InvalidOperationException("RabbitMQ channel is not initialized.");

        channel.ExchangeDeclare(Exchanges.ProjectEvents, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ExchangeDeclare(Exchanges.FileEvents, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ExchangeDeclare(Exchanges.SubscriptionEvents, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ExchangeDeclare(Exchanges.ChatEvents, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ExchangeDeclare(Exchanges.FriendEvents, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ExchangeDeclare(Exchanges.NotificationEvents, ExchangeType.Topic, durable: true, autoDelete: false);

        _logger.LogInformation("RabbitMQ exchanges initialized: {Exchanges}",
            string.Join(", ", Exchanges.ProjectEvents, Exchanges.FileEvents, Exchanges.SubscriptionEvents, Exchanges.ChatEvents, Exchanges.FriendEvents, Exchanges.NotificationEvents));
    }

    public Task PublishAsync(IEvent @event, string exchange, string routingKey, CancellationToken cancellationToken = default)
    {
        return PublishInternalAsync(@event, exchange, routingKey, cancellationToken);
    }

    public Task PublishAsync(IEvent @event, CancellationToken cancellationToken = default)
    {
        if (!_exchangeMapping.TryGetValue(@event.EventType, out var exchange))
        {
            throw new InvalidOperationException($"No exchange mapping found for event type: {@event.EventType}");
        }

        return PublishInternalAsync(@event, exchange, @event.EventType, cancellationToken);
    }

    private async Task PublishInternalAsync(IEvent @event, string exchange, string routingKey, CancellationToken cancellationToken)
    {
        try
        {
            await EnsureConnectedAsync(cancellationToken);

            var envelope = new EventEnvelope
            {
                EventId = Guid.NewGuid().ToString(),
                Timestamp = DateTime.UtcNow,
                Producer = GetProducerName(),
                Type = @event.EventType,
                SchemaVersion = @event.SchemaVersion,
                Payload = @event
            };

            var json = JsonSerializer.Serialize(envelope, _jsonOptions);
            var body = Encoding.UTF8.GetBytes(json);

            var channel = _channel ?? throw new InvalidOperationException("RabbitMQ channel is not initialized.");
            var properties = channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = envelope.EventId;
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            properties.Type = @event.EventType;
            properties.Headers = new Dictionary<string, object>
            {
                { "schemaVersion", @event.SchemaVersion },
                { "producer", envelope.Producer }
            };

            channel.BasicPublish(
                exchange: exchange,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            _logger.LogDebug("Event published: {EventType} to {Exchange} with key {RoutingKey}",
                @event.EventType, exchange, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType} to {Exchange}",
                @event.EventType, exchange);
            throw;
        }
    }

    private string GetProducerName()
    {
        return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Unknown";
    }

    private void DisposeConnectionResources()
    {
        try
        {
            _channel?.Close();
        }
        catch
        {
        }

        try
        {
            _channel?.Dispose();
        }
        catch
        {
        }

        try
        {
            _connection?.Close();
        }
        catch
        {
        }

        try
        {
            _connection?.Dispose();
        }
        catch
        {
        }

        _channel = null;
        _connection = null;
    }

    public void Dispose()
    {
        DisposeConnectionResources();
    }
}
