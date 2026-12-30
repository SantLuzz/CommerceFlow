namespace CommerceFlow.Common.Contracts.Integrations.Events;

public record StockRejected(
    Guid EventId,
    Guid OrderId,
    DateTimeOffset OccurredAt,
    string Reason);