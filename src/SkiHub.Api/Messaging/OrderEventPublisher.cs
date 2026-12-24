using System.Text.Json;
using RabbitMQ.Client;
using SkiHub.Contracts;

namespace SkiHub.Api.Messaging;

public sealed class OrderEventPublisher(IConfiguration configuration, ILogger<OrderEventPublisher> logger) : IAsyncDisposable
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = configuration["RABBITMQ_HOST"] ?? throw new InvalidOperationException("RABBITMQ_HOST is required."),
        Port = int.Parse(configuration["RABBITMQ_PORT"] ?? "5672"),
        UserName = configuration["RABBITMQ_USER"] ?? throw new InvalidOperationException("RABBITMQ_USER is required."),
        Password = configuration["RABBITMQ_PASSWORD"] ?? throw new InvalidOperationException("RABBITMQ_PASSWORD is required."),
        AutomaticRecoveryEnabled = true,
        NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
    };
    private readonly string _queue = configuration["ORDER_EVENTS_QUEUE"] ?? "skihub.order-events";
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public async Task PublishAsync(OrderEvent message, CancellationToken cancellationToken = default)
    {
        var connection = await GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync($"{_queue}.dead", durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum" }, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-dead-letter-exchange"] = "",
                ["x-dead-letter-routing-key"] = $"{_queue}.dead"
            }, cancellationToken: cancellationToken);
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        var properties = new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = message.EventId };
        await channel.BasicPublishAsync("", _queue, mandatory: true, basicProperties: properties, body: body,
            cancellationToken: cancellationToken);
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { IsOpen: true }) return _connection;
        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true }) return _connection;
            if (_connection is not null) await _connection.DisposeAsync();
            logger.LogInformation("Connecting to RabbitMQ at {Host}:{Port}", _factory.HostName, _factory.Port);
            _connection = await _factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally { _connectionLock.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
        _connectionLock.Dispose();
    }
}
