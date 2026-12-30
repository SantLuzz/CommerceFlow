namespace CommerceFlow.Common.Contracts.Integrations.Events;

public record StockReserved(
    Guid EventId,
    Guid OrderId,
    DateTimeOffset OccurredAt);