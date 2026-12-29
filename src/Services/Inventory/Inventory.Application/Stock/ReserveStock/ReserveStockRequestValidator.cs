using FluentValidation;

namespace Inventory.Application.Stock.ReserveStock;

public sealed class ReserveStockRequestValidator : AbstractValidator<ReserveStockRequest>
{
    public ReserveStockRequestValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items)
            .NotNull()
            .SetValidator(new ReserveStockItemRequestValidator());

        RuleFor(x => x.Items)
            .Must(items => items is null ||
                items.Where(x => x is not null).Select(x => x.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Products must be unique within a reservation.");
    }
}

public sealed class ReserveStockItemRequestValidator : AbstractValidator<ReserveStockItemRequest>
{
    public ReserveStockItemRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
