using FluentValidation;

namespace Inventory.Application.Stock.ReleaseStock;

public sealed class ReleaseStockRequestValidator : AbstractValidator<ReleaseStockRequest>
{
    public ReleaseStockRequestValidator()
    {
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items)
            .NotNull()
            .SetValidator(new ReleaseStockItemRequestValidator());

        RuleFor(x => x.Items)
            .Must(items => items is null ||
                items.Where(x => x is not null).Select(x => x.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Products must be unique within a release.");
    }
}

public sealed class ReleaseStockItemRequestValidator : AbstractValidator<ReleaseStockItemRequest>
{
    public ReleaseStockItemRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
