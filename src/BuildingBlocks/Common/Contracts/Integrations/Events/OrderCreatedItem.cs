namespace CommerceFlow.Common.Contracts.Integrations.Events;

public record OrderCreatedItem(Guid ProductId, int Quantity);
