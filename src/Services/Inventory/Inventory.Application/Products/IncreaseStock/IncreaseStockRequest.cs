namespace Inventory.Application.Products.IncreaseStock;

public sealed record IncreaseStockRequest(Guid ProductId, int Quantity);
