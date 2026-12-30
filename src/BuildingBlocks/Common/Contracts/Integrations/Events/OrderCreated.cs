namespace CommerceFlow.Common.Contracts.Integrations.Events;

public record OrderCreated(
    Guid EventId,
    Guid OrderId,
    DateTimeOffset OccurredAt,
    IReadOnlyList<OrderCreatedItem> Items);