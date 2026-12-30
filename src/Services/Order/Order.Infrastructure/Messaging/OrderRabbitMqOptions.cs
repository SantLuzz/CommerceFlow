using CommerceFlow.Messaging.RabbitMq.Messaging;

namespace Order.Infrastructure.Messaging;

public sealed class OrderRabbitMqOptions : RabbitMqOptions
{
    public string OrderCreatedQueueName { get; set; } = string.Empty;
    public string StockReservationResultQueueName { get; set; } = string.Empty;
    public string StockReservationResultDeadLetterExchangeName { get; set; } = string.Empty;
    public string StockReservationResultDeadLetterQueueName { get; set; } = string.Empty;
    public string StockReservationResultDeadLetterRoutingKey { get; set; } = string.Empty;
    public string OrderCreatedRoutingKey { get; set; } = string.Empty;
    public string StockReservedBindingKey { get; set; } = string.Empty;
    public string StockRejectedBindingKey { get; set; } = string.Empty;
}
