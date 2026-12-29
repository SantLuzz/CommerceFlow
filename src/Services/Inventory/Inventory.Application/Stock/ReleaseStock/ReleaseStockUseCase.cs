using CommerceFlow.Common.Validation;
using ErrorOr;
using FluentValidation;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Stock.ReleaseStock;

public sealed class ReleaseStockUseCase(IProductRepository repository, IValidator<ReleaseStockRequest> validator)
{
    public async Task<ErrorOr<IReadOnlyList<ProductDto>>> ExecuteAsync(ReleaseStockRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Error.Validation(code: "Request", description: "Request is required.");

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            return ValidationErrorMapper.Map(validation);

        var products = await repository.GetByIdsAsync(request.Items.Select(x => x.ProductId).ToArray(), cancellationToken);
        var byId = products.ToDictionary(x => x.Id);

        foreach (var item in request.Items)
        {
            if (!byId.TryGetValue(item.ProductId, out var product))
                return Error.NotFound(code: "Inventory.ProductNotFound", description: $"Product {item.ProductId} was not found.");

            if (product.ReservedQuantity < item.Quantity || product.AvailableQuantity > int.MaxValue - item.Quantity)
                return Error.Conflict(code: "Inventory.InsufficientReservedStock", description: $"Product {item.ProductId} cannot release that quantity.");
        }

        foreach (var item in request.Items)
            byId[item.ProductId].Release(item.Quantity);

        try
        {
            await repository.SaveChangesAsync(products, cancellationToken);
        }
        catch (StockConcurrencyException error)
        {
            return Error.Conflict(code: "Inventory.StockConcurrency", description: error.Message);
        }

        return products.Select(ProductDto.FromDomain).ToArray();
    }
}
