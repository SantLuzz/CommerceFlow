using System.Text.Json;
using CommerceFlow.Common.Contracts.Integrations.Events;
using CommerceFlow.Messaging.RabbitMq;
using CommerceFlow.Order.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Order.Infrastructure.Messaging;

public class RabbitMqOrderEventPublisher(
    RabbitMqConnectionManager connectionManager,
    IOptions<OrderRabbitMqOptions> options,
    ILogger<RabbitMqOrderEventPublisher> logger) : IOrderEventPublisher
{
    public Task PublishOrderCreatedEventAsync(OrderCreated orderCreated, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orderCreated);
        return PublishWithRetryAsync(orderCreated, cancellationToken);
    }

    private async Task PublishWithRetryAsync(OrderCreated orderCreated, CancellationToken cancellationToken)
    {
        var maxAttempts = options.Value.MaxRetryAttemp;
        if (maxAttempts < 1)
            throw new InvalidOperationException("RabbitMq:MaxRetryAttemp must be at least 1.");

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await PublishOnceAsync(orderCreated, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (attempt == maxAttempts)
                {
                    logger.LogError(ex, "Failed to publish OrderCreated for order {OrderId} after {Max} attempts.", orderCreated.OrderId, maxAttempts);
                    throw new InvalidOperationException($"Failed to publish OrderCreated for order {orderCreated.OrderId}.", ex);
                }

                logger.LogWarning(ex, "Failed to publish OrderCreated for order {OrderId}. Attempt {Attempt} of {Max}.", orderCreated.OrderId, attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
            }
        }
    }

    private async Task PublishOnceAsync(OrderCreated orderCreated, CancellationToken cancellationToken)
    {
        var connection = await connectionManager.GetConnectionAsync(cancellationToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
            
        await using var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: options.Value.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(orderCreated);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            Persistent = true,
            MessageId = orderCreated.EventId.ToString()
        };

        await channel.BasicPublishAsync(
            exchange: options.Value.ExchangeName,
            routingKey: options.Value.OrderCreatedRoutingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}
