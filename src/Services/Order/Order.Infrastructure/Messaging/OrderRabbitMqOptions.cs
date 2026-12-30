using CommerceFlow.Messaging.RabbitMq.Messaging;

namespace Order.Infrastructure.Messaging;

public sealed class OrderRabbitMqOptions : RabbitMqOptions
{
    public string StockReservationResultQueueName { get; set; } = string.Empty;
    public string OrderCreatedRoutingKey { get; set; } = string.Empty;
    public string StockReservedBindingKey { get; set; } = string.Empty;
    public string StockRejectedBindingKey { get; set; } = string.Empty;
}
