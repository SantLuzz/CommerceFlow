using Inventory.Domain;

namespace Inventory.Application.Stock;

public sealed record ProductDto(Guid Id, string Sku, string Name, int AvailableQuantity, int ReservedQuantity)
{
    public static ProductDto FromDomain(Product product) =>
        new(product.Id, product.Sku, product.Name, product.AvailableQuantity, product.ReservedQuantity);
}
