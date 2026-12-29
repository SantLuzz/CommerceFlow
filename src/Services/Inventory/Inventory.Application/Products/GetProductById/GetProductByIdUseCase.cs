using CommerceFlow.Common.Validation;
using ErrorOr;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Stock;

namespace Inventory.Application.Products.GetProductById;

public sealed class GetProductByIdUseCase(IProductRepository repository, IValidator<GetProductByIdRequest> validator)
{
    public async Task<ErrorOr<ProductDto>> ExecuteAsync(GetProductByIdRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        return product is null
            ? Error.NotFound(code: "Inventory.ProductNotFound", description: $"Product {request.Id} was not found.")
            : ProductDto.FromDomain(product);
    }
}
