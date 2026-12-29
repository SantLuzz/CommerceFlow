using Inventory.Application.Abstractions;
using Inventory.Application.Stock;

namespace Inventory.Application.Products.ListProducts;

public sealed class ListProductsUseCase(IProductRepository repository)
{
    public async Task<IReadOnlyList<ProductDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetAllAsync(cancellationToken)).Select(ProductDto.FromDomain).ToArray();
}
