using ErrorOr;
using FluentValidation;
using Order.Application.Abstractions;
using Order.Domain;
using CommerceFlow.Common.Validation;
using Order.Application.Orders.DTOs;
using CommerceFlow.Order.Application.Abstractions;
using CommerceFlow.Common.Contracts.Integrations.Events;

namespace Order.Application.Orders.CreateOrder;

public sealed class CreateOrderUseCase(
    IOrderRepository repository,
    IValidator<CreateOrderRequest> validator,
    IOrderEventPublisher orderEventPublisher)
{
    private readonly IOrderRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IValidator<CreateOrderRequest> _validator = validator ?? throw new ArgumentNullException(nameof(validator));

    public async Task<ErrorOr<OrderDto>> ExecuteAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var items = request.Items.Select(item =>
            new OrderItem(item.ProductId, item.Quantity, item.UnitPrice));

        var order = new Domain.Order(Guid.NewGuid(), items);
        await _repository.AddAsync(order, cancellationToken);

        var orderCreated = new OrderCreated(
            Guid.NewGuid(),
            order.Id,
            DateTimeOffset.UtcNow,
            order.Items
                .Select(item => new OrderCreatedItem(item.ProductId, item.Quantity))
                .ToArray()
        );

        await orderEventPublisher.PublishOrderCreatedEventAsync(orderCreated, cancellationToken);

        return OrderDto.FromDomain(order);
    }
}
