using FluentValidation;

namespace Order.Application.Orders.GetOrderById;

public sealed class GetOrderByIdRequestValidator : AbstractValidator<GetOrderByIdRequest>
{
    public GetOrderByIdRequestValidator()
    {
        RuleFor(request => request.Id)
            .NotEmpty().WithMessage("Order ID cannot be empty.");
    }
}
