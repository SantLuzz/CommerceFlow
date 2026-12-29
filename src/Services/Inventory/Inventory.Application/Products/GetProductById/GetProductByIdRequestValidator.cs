using FluentValidation;

namespace Inventory.Application.Products.GetProductById;

public sealed class GetProductByIdRequestValidator : AbstractValidator<GetProductByIdRequest>
{
    public GetProductByIdRequestValidator() => RuleFor(x => x.Id).NotEmpty();
}
