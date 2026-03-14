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
    private readonly IConnection _connection;
    private IModel _channel;
    private readonly ILogger<RabbitMQEventConsumer> _logger;
    private readonly IEventConsumerRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly JsonSerializerOptions _jsonOptions;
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

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        var factory = new ConnectionFactory
        {
            HostName = rabbitMqOptions.Value.HostName,
            Port = rabbitMqOptions.Value.Port,
            UserName = rabbitMqOptions.Value.UserName,
            Password = rabbitMqOptions.Value.Password,
            VirtualHost = rabbitMqOptions.Value.VirtualHost,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(rabbitMqOptions.Value.ConnectionTimeout),
            RequestedHeartbeat = TimeSpan.FromSeconds(rabbitMqOptions.Value.RequestedHeartbeat)
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        SetupQueue();
    }

    private void SetupQueue()
    {
        var dlqName = $"{_queueName}.dlq";
        
        
        TryWithChannelRecovery(() =>
        {
            _channel.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        });

        
        TryWithChannelRecovery(() =>
        {
            _channel.QueueDeclare(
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
            _channel.QueueDeclarePassive(_queueName);
            _logger.LogInformation("Queue {QueueName} already exists, using existing queue.", _queueName);
            declared = true;
        }, catchOperationInterrupted: true))
        {
            
        }
        else if (!declared)
        {
            
            if (TryWithChannelRecovery(() =>
            {
                _channel.QueueDeclare(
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
                    _channel.QueueDeclare(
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
                _channel.QueueBind(
                    queue: _queueName,
                    exchange: _exchange,
                    routingKey: _routingKeyPattern);
                _logger.LogInformation("Queue {QueueName} bound to exchange {Exchange} with pattern {Pattern}",
                    _queueName, _exchange, _routingKeyPattern);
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

        _channel = _connection.CreateModel();
        
        
        _channel.ExchangeDeclare(_exchange, ExchangeType.Topic, durable: true, autoDelete: false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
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
                    _channel.BasicNack(deliveryTag, false, false); 
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var processedEventsRepository = scope.ServiceProvider.GetRequiredService<IProcessedEventsRepository>();

                var isProcessed = await processedEventsRepository.IsProcessedAsync(
                    envelope.EventId, _serviceName, stoppingToken);

                if (isProcessed)
                {
                    _logger.LogInformation("Event {EventId} already processed, skipping",
                        envelope.EventId);
                    _channel.BasicAck(deliveryTag, false);
                    return;
                }

                var handler = _registry.GetHandler(envelope.Type);
                if (handler == null)
                {
                    _logger.LogWarning("No handler registered for event type {EventType}",
                        envelope.Type);
                    _channel.BasicNack(deliveryTag, false, false);
                    return;
                }

                await handler(envelope, stoppingToken);

                await processedEventsRepository.MarkAsProcessedAsync(
                    envelope.EventId, _serviceName, stoppingToken);

                _channel.BasicAck(deliveryTag, false);

                _logger.LogDebug("Event {EventId} of type {EventType} processed successfully",
                    envelope.EventId, envelope.Type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event from queue {QueueName}",
                    _queueName);

                var retryCount = GetRetryCount(ea.BasicProperties);
                if (retryCount < 3)
                {
                    _channel.BasicNack(deliveryTag, false, true); 
                }
                else
                {
                    _channel.BasicNack(deliveryTag, false, false);
                }
            }
        };

        _channel.BasicConsume(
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

    public override void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
        base.Dispose();
    }
}

