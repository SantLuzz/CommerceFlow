using CommerceFlow.Messaging.RabbitMq.Messaging;

namespace Inventory.Infrastructure.Messaging;

public sealed class InventoryRabbitMqOptions : RabbitMqOptions
{
    public string OrderCreatedQueueName { get; set; } = string.Empty;
    public string OrderCreatedBindingKey { get; set; } = string.Empty;
    public string StockReservedRoutingKey { get; set; } = string.Empty;
    public string StockRejectedRoutingKey { get; set; } = string.Empty;
}
