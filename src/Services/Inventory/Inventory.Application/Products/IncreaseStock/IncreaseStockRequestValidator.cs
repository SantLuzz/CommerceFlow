using FluentValidation;

namespace Inventory.Application.Products.IncreaseStock;

public sealed class IncreaseStockRequestValidator : AbstractValidator<IncreaseStockRequest>
{
    public IncreaseStockRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
