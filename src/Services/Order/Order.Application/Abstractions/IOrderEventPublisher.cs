using CommerceFlow.Common.Contracts.Integrations.Events;

namespace CommerceFlow.Order.Application.Abstractions;

public interface IOrderEventPublisher
{
    Task PublishOrderCreatedEventAsync(OrderCreated orderCreated, CancellationToken cancellationToken = default);
}