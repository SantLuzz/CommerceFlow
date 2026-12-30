using CommerceFlow.Messaging.RabbitMq;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Inventory.Infrastructure.Messaging;

public sealed class InventoryRabbitMqTopology(
    RabbitMqConnectionManager connectionManager,
    IOptions<InventoryRabbitMqOptions> options) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var config = options.Value;
        var connection = await connectionManager.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(config.ExchangeName, ExchangeType.Topic,
            durable: true, autoDelete: false, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(config.OrderCreatedDeadLetterExchangeName, ExchangeType.Direct,
            durable: true, autoDelete: false, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(config.OrderCreatedDeadLetterQueueName,
            durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(config.OrderCreatedDeadLetterQueueName,
            config.OrderCreatedDeadLetterExchangeName, config.OrderCreatedDeadLetterRoutingKey,
            cancellationToken: cancellationToken);

        var arguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = config.OrderCreatedDeadLetterExchangeName,
            ["x-dead-letter-routing-key"] = config.OrderCreatedDeadLetterRoutingKey
        };

        await channel.QueueDeclareAsync(config.OrderCreatedQueueName,
            durable: true, exclusive: false, autoDelete: false, arguments: arguments,
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(config.OrderCreatedQueueName, config.ExchangeName,
            config.OrderCreatedBindingKey, cancellationToken: cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
