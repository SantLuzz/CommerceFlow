using ErrorOr;
using FluentValidation;
using Order.Application.Abstractions;
using CommerceFlow.Common.Validation;
using Order.Application.Orders.DTOs;

namespace Order.Application.Orders.GetOrderById;

public sealed class GetOrderByIdUseCase(IOrderRepository repository, IValidator<GetOrderByIdRequest> validator)
{
    private readonly IOrderRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IValidator<GetOrderByIdRequest> _validator = validator ?? throw new ArgumentNullException(nameof(validator));

    public async Task<ErrorOr<OrderDto>> ExecuteAsync(GetOrderByIdRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var order = await _repository.GetByIdAsync(request.Id, cancellationToken);
        return order is null
            ? Error.NotFound(code: "Order.NotFound", description: $"Order {request.Id} was not found.")
            : OrderDto.FromDomain(order);
    }
}
