using System.Text.Json;
using CommerceFlow.Common.Contracts.Integrations.Events;
using CommerceFlow.Messaging.RabbitMq;
using CommerceFlow.Order.Application.Abstractions;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Order.Infrastructure.Messaging;

public class RabbitMqOrderEventPublisher(RabbitMqConnectionManager connectionManager,
    IOptions<OrderRabbitMqOptions> options) : IOrderEventPublisher
{

    public async Task PublishOrderCreatedEventAsync(OrderCreated orderCreated, CancellationToken cancellationToken = default)
    {
        await using var channel = await CreateChannel(cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: options.Value.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken
        );

        await channel.QueueDeclareAsync(
            queue: options.Value.StockReservationResultQueueName,
            durable: true,
            autoDelete: false,
            exclusive: false,
            cancellationToken: cancellationToken
        );

        await channel.QueueBindAsync(
            queue: options.Value.StockReservationResultQueueName,
            exchange: options.Value.ExchangeName,
            routingKey: options.Value.OrderCreatedRoutingKey
        );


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
            cancellationToken: cancellationToken
        );
    }

    private async Task<IChannel> CreateChannel(CancellationToken cancellationToken)
    {
        var connection = await connectionManager.GetConnectionAsync(cancellationToken);
        return await connection.CreateChannelAsync(cancellationToken: cancellationToken);
    }
}