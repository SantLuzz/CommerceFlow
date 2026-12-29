using CommerceFlow.Common.Validation;
using ErrorOr;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Stock;
using Inventory.Domain;

namespace Inventory.Application.Products.CreateProduct;

public sealed class CreateProductUseCase(IProductRepository repository, IValidator<CreateProductRequest> validator)
{
    public async Task<ErrorOr<ProductDto>> ExecuteAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await repository.SkuExistsAsync(sku, cancellationToken))
            return Error.Conflict(code: "Inventory.DuplicateSku", description: $"SKU '{sku}' already exists.");

        var product = new Product(Guid.NewGuid(), sku, request.Name, request.InitialQuantity);
        try
        {
            await repository.AddAsync(product, cancellationToken);
        }
        catch (DuplicateSkuException error)
        {
            return Error.Conflict(code: "Inventory.DuplicateSku", description: error.Message);
        }

        return ProductDto.FromDomain(product);
    }
}
