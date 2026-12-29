namespace Inventory.Application.Products.CreateProduct;

public sealed record CreateProductRequest(string Sku, string Name, int InitialQuantity);
