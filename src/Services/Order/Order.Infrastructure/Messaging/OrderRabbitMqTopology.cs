using CommerceFlow.Messaging.RabbitMq;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Order.Infrastructure.Messaging;

public sealed class OrderRabbitMqTopology(
    RabbitMqConnectionManager connectionManager,
    IOptions<OrderRabbitMqOptions> options) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var config = options.Value;
        var connection = await connectionManager.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(config.ExchangeName, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(config.StockReservationResultDeadLetterExchangeName, ExchangeType.Direct,
            durable: true, autoDelete: false, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(config.StockReservationResultDeadLetterQueueName,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(config.StockReservationResultDeadLetterQueueName,
            config.StockReservationResultDeadLetterExchangeName, config.StockReservationResultDeadLetterRoutingKey,
            cancellationToken: cancellationToken);

        var arguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = config.StockReservationResultDeadLetterExchangeName,
            ["x-dead-letter-routing-key"] = config.StockReservationResultDeadLetterRoutingKey
        };

        await channel.QueueDeclareAsync(config.StockReservationResultQueueName,
            durable: true, exclusive: false, autoDelete: false, arguments: arguments,
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(config.StockReservationResultQueueName, config.ExchangeName,
            config.StockReservedBindingKey, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(config.StockReservationResultQueueName, config.ExchangeName,
            config.StockRejectedBindingKey, cancellationToken: cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
