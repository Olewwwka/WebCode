using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.Messaging;

public class RabbitMQEventConsumer : BackgroundService
{
    private IConnection? _connection;
    private IModel? _channel;
    private readonly ILogger<RabbitMQEventConsumer> _logger;
    private readonly IEventConsumerRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly RabbitMQOptions _rabbitMqOptions;
    private readonly string _queueName;
    private readonly string _serviceName;
    private readonly string _exchange;
    private readonly string _routingKeyPattern;

    public RabbitMQEventConsumer(
        IOptions<RabbitMQOptions> rabbitMqOptions,
        IEventConsumerRegistry registry,
        IServiceScopeFactory scopeFactory,
        ILogger<RabbitMQEventConsumer> logger,
        string queueName,
        string serviceName,
        string exchange,
        string routingKeyPattern)
    {
        _registry = registry;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _queueName = queueName;
        _serviceName = serviceName;
        _exchange = exchange;
        _routingKeyPattern = routingKeyPattern;
        _rabbitMqOptions = rabbitMqOptions.Value;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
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

    private async Task EnsureConnectedAsync(CancellationToken stoppingToken)
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
        {
            return;
        }

        var attempt = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            attempt++;

            try
            {
                DisposeConnectionResources();

                var factory = CreateConnectionFactory();
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                SetupQueue();

                _logger.LogInformation(
                    "RabbitMQ consumer connected for queue {QueueName} on attempt {Attempt}",
                    _queueName,
                    attempt);

                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(attempt * 2, 15));

                _logger.LogWarning(
                    ex,
                    "Failed to connect RabbitMQ consumer for queue {QueueName} (attempt {Attempt}). Retrying in {DelaySeconds}s",
                    _queueName,
                    attempt,
                    delay.TotalSeconds);

                await Task.Delay(delay, stoppingToken);
            }
        }
    }

    private void SetupQueue()
    {
        var dlqName = $"{_queueName}.dlq";

        TryWithChannelRecovery(() =>
        {
            _channel!.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        });

        TryWithChannelRecovery(() =>
        {
            _channel!.QueueDeclare(
                queue: dlqName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);
        }, logWarning: true, warningMessage: $"Failed to declare DLQ {dlqName}, continuing...");

        var arguments = new Dictionary<string, object>
        {
            { "x-dead-letter-exchange", "" },
            { "x-dead-letter-routing-key", dlqName },
            { "x-message-ttl", 300000 }
        };

        var declared = false;

        if (TryWithChannelRecovery(() =>
        {
            _channel!.QueueDeclarePassive(_queueName);
            _logger.LogInformation("Queue {QueueName} already exists, using existing queue.", _queueName);
            declared = true;
        }, catchOperationInterrupted: true))
        {
        }
        else if (!declared)
        {
            if (TryWithChannelRecovery(() =>
            {
                _channel!.QueueDeclare(
                    queue: _queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: arguments);
                _logger.LogInformation("Queue {QueueName} declared with TTL/DLQ.", _queueName);
                declared = true;
            }, catchOperationInterrupted: true))
            {
            }
            else if (!declared)
            {
                TryWithChannelRecovery(() =>
                {
                    _channel!.QueueDeclare(
                        queue: _queueName,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null);
                    _logger.LogInformation("Queue {QueueName} declared without TTL args.", _queueName);
                    declared = true;
                });
            }
        }

        if (declared)
        {
            TryWithChannelRecovery(() =>
            {
                _channel!.QueueBind(
                    queue: _queueName,
                    exchange: _exchange,
                    routingKey: _routingKeyPattern);
                _logger.LogInformation(
                    "Queue {QueueName} bound to exchange {Exchange} with pattern {Pattern}",
                    _queueName,
                    _exchange,
                    _routingKeyPattern);
            });
        }
    }

    private bool TryWithChannelRecovery(
        Action action,
        bool catchOperationInterrupted = false,
        bool logWarning = false,
        string? warningMessage = null)
    {
        while (true)
        {
            try
            {
                EnsureChannelOpen();
                action();
                return true;
            }
            catch (RabbitMQ.Client.Exceptions.OperationInterruptedException) when (catchOperationInterrupted)
            {
                return false;
            }
            catch (RabbitMQ.Client.Exceptions.AlreadyClosedException ex)
            {
                _logger.LogWarning(ex, "Channel was closed, recreating channel");
                RecreateChannel();
                continue;
            }
            catch (Exception ex) when (logWarning)
            {
                _logger.LogWarning(ex, warningMessage ?? "Operation failed");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Operation failed after channel recovery attempts");
                throw;
            }
        }
    }

    private void EnsureChannelOpen()
    {
        if (_connection == null || !_connection.IsOpen)
        {
            throw new InvalidOperationException(
                $"RabbitMQ connection for queue {_queueName} is not available.");
        }

        if (_channel == null || _channel.IsClosed)
        {
            RecreateChannel();
        }
    }

    private void RecreateChannel()
    {
        try
        {
            _channel?.Close();
            _channel?.Dispose();
        }
        catch
        {
        }

        if (_connection == null || !_connection.IsOpen)
        {
            throw new InvalidOperationException(
                $"RabbitMQ connection for queue {_queueName} is not available.");
        }

        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true, autoDelete: false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await EnsureConnectedAsync(stoppingToken);

        var channel = _channel ?? throw new InvalidOperationException(
            $"RabbitMQ channel for queue {_queueName} was not initialized.");

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var deliveryTag = ea.DeliveryTag;

            try
            {
                var envelope = JsonSerializer.Deserialize<EventEnvelope>(message, _jsonOptions);
                if (envelope == null)
                {
                    _logger.LogWarning("Failed to deserialize event envelope");
                    channel.BasicNack(deliveryTag, false, false);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var processedEventsRepository = scope.ServiceProvider.GetRequiredService<IProcessedEventsRepository>();

                var isProcessed = await processedEventsRepository.IsProcessedAsync(
                    envelope.EventId, _serviceName, stoppingToken);

                if (isProcessed)
                {
                    _logger.LogInformation("Event {EventId} already processed, skipping", envelope.EventId);
                    channel.BasicAck(deliveryTag, false);
                    return;
                }

                var handler = _registry.GetHandler(envelope.Type);
                if (handler == null)
                {
                    _logger.LogWarning("No handler registered for event type {EventType}", envelope.Type);
                    channel.BasicNack(deliveryTag, false, false);
                    return;
                }

                await handler(envelope, stoppingToken);

                await processedEventsRepository.MarkAsProcessedAsync(
                    envelope.EventId, _serviceName, stoppingToken);

                channel.BasicAck(deliveryTag, false);

                _logger.LogDebug(
                    "Event {EventId} of type {EventType} processed successfully",
                    envelope.EventId,
                    envelope.Type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event from queue {QueueName}", _queueName);

                var retryCount = GetRetryCount(ea.BasicProperties);
                if (retryCount < 3)
                {
                    channel.BasicNack(deliveryTag, false, true);
                }
                else
                {
                    channel.BasicNack(deliveryTag, false, false);
                }
            }
        };

        channel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Event consumer started for queue {QueueName}", _queueName);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private int GetRetryCount(IBasicProperties properties)
    {
        if (properties.Headers != null &&
            properties.Headers.TryGetValue("x-retry-count", out var retryCountObj) &&
            retryCountObj is int retryCount)
        {
            return retryCount;
        }

        return 0;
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

    public override void Dispose()
    {
        DisposeConnectionResources();
        base.Dispose();
    }
}
