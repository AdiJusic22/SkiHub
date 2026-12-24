using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SkiHub.Contracts;

namespace SkiHub.Worker;

public sealed class OrderNotificationWorker(IConfiguration configuration, ILogger<OrderNotificationWorker> logger) : BackgroundService
{
    private readonly string _connectionString = configuration["DATABASE_CONNECTION"]
        ?? throw new InvalidOperationException("DATABASE_CONNECTION is required.");
    private readonly string _queue = configuration["ORDER_EVENTS_QUEUE"] ?? "skihub.order-events";
    private readonly ConnectionFactory _factory = new()
    {
        HostName = configuration["RABBITMQ_HOST"] ?? throw new InvalidOperationException("RABBITMQ_HOST is required."),
        Port = int.Parse(configuration["RABBITMQ_PORT"] ?? "5672"),
        UserName = configuration["RABBITMQ_USER"] ?? throw new InvalidOperationException("RABBITMQ_USER is required."),
        Password = configuration["RABBITMQ_PASSWORD"] ?? throw new InvalidOperationException("RABBITMQ_PASSWORD is required."),
        AutomaticRecoveryEnabled = true,
        NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(1);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await _factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync($"{_queue}.dead", durable: true, exclusive: false, autoDelete: false,
                    arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum" }, cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(_queue, durable: true, exclusive: false, autoDelete: false,
                    arguments: new Dictionary<string, object?>
                    {
                        ["x-queue-type"] = "quorum",
                        ["x-dead-letter-exchange"] = "",
                        ["x-dead-letter-routing-key"] = $"{_queue}.dead"
                    }, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, args) =>
                {
                    var payload = Encoding.UTF8.GetString(args.Body.Span);
                    try
                    {
                        var message = JsonSerializer.Deserialize<OrderEvent>(payload)
                            ?? throw new InvalidDataException("Order event body was empty.");
                        await PersistNotificationWithRetryAsync(message, stoppingToken);
                        await channel.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogError(ex, "Could not process order event {MessageId}; sending it to dead-letter queue", args.BasicProperties.MessageId);
                        await channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    }
                };
                await channel.BasicConsumeAsync(_queue, autoAck: false, consumer, cancellationToken: stoppingToken);
                logger.LogInformation("Listening for order events on {Queue}", _queue);
                delay = TimeSpan.FromSeconds(1);
                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Order notification worker connection failed; retrying in {DelaySeconds} seconds", delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken);
                delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 30));
            }
        }
    }

    private async Task PersistNotificationWithRetryAsync(OrderEvent message, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    IF NOT EXISTS (SELECT 1 FROM dbo.UserNotifications WHERE EventKey = @EventKey)
                    INSERT INTO dbo.UserNotifications (UserId, EventKey, Title, Message, CreatedAtUtc, IsRead)
                    VALUES (@UserId, @EventKey, @Title, @Message, @CreatedAtUtc, 0);
                    """;
                var statusText = message.Status switch
                {
                    OrderEventStatus.Received => "zaprimljena",
                    OrderEventStatus.Processing => "u obradi",
                    OrderEventStatus.Shipped => "poslana",
                    OrderEventStatus.ReadyForPickup => "spremna za preuzimanje",
                    OrderEventStatus.Completed => "završena",
                    OrderEventStatus.Cancelled => "otkazana",
                    _ => "ažurirana"
                };
                command.Parameters.Add(new SqlParameter("@UserId", System.Data.SqlDbType.Int) { Value = message.UserId });
                command.Parameters.Add(new SqlParameter("@EventKey", System.Data.SqlDbType.NVarChar, 100) { Value = message.EventId });
                command.Parameters.Add(new SqlParameter("@Title", System.Data.SqlDbType.NVarChar, 160) { Value = $"Narudžba #{message.OrderId}" });
                command.Parameters.Add(new SqlParameter("@Message", System.Data.SqlDbType.NVarChar, 500) { Value = $"Status narudžbe je {statusText}." });
                command.Parameters.Add(new SqlParameter("@CreatedAtUtc", System.Data.SqlDbType.DateTime2) { Value = message.OccurredAtUtc });
                await command.ExecuteNonQueryAsync(cancellationToken);
                logger.LogInformation("Saved notification {EventId} for order {OrderId}", message.EventId, message.OrderId);
                return;
            }
            catch (Exception ex) when (attempt < 4 && ex is not OperationCanceledException)
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                logger.LogWarning(ex, "Notification persistence attempt {Attempt} failed; retrying in {DelaySeconds} seconds", attempt, delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken);
            }
        }
    }
}
