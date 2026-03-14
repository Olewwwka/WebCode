namespace Shared.Infrastructure.Messaging;

public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    public required string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public required string UserName { get; init; } = "guest";
    public required string Password { get; init; } = "guest";
    public string VirtualHost { get; init; } = "/";
    public int ConnectionTimeout { get; init; } = 30;
    public int RequestedHeartbeat { get; init; } = 60;
}

