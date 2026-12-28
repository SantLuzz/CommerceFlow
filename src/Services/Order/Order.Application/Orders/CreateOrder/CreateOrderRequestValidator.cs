using FluentValidation;

namespace Order.Application.Orders.CreateOrder;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(request => request.Items)
            .NotEmpty().WithMessage("An order must contain at least one item.");

        RuleForEach(request => request.Items)
            .NotNull().WithMessage("Order items cannot be null.")
            .SetValidator(new CreateOrderItemRequestValidator());
    }
}
