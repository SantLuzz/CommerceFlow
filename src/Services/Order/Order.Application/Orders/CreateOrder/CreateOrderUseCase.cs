using ErrorOr;
using FluentValidation;
using Order.Application.Abstractions;
using Order.Domain;
using CommerceFlow.Common.Validation;
using Order.Application.Orders.DTOs;

namespace Order.Application.Orders.CreateOrder;

public sealed class CreateOrderUseCase(IOrderRepository repository, IValidator<CreateOrderRequest> validator)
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

        return OrderDto.FromDomain(order);
    }
}
