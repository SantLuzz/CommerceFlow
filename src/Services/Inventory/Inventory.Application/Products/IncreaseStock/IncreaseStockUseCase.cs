using CommerceFlow.Common.Validation;
using ErrorOr;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Application.Stock;

namespace Inventory.Application.Products.IncreaseStock;

public sealed class IncreaseStockUseCase(IProductRepository repository, IValidator<IncreaseStockRequest> validator)
{
    public async Task<ErrorOr<ProductDto>> ExecuteAsync(IncreaseStockRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await validator.ValidateAsync(request, cancellationToken);

        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var product = await repository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            return Error.NotFound(code: "Inventory.ProductNotFound", description: $"Product {request.ProductId} was not found.");

        if (product.AvailableQuantity > int.MaxValue - request.Quantity)
            return Error.Conflict(code: "Inventory.StockOverflow", description: "Stock quantity would overflow.");

        product.IncreaseStock(request.Quantity);

        try
        {
            await repository.SaveChangesAsync([product], cancellationToken);
        }
        catch (StockConcurrencyException error)
        {
            return Error.Conflict(code: "Inventory.StockConcurrency", description: error.Message);
        }

        return ProductDto.FromDomain(product);
    }
}
