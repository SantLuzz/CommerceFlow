namespace Inventory.Application.Stock.ReleaseStock;

public sealed record ReleaseStockRequest(IReadOnlyList<ReleaseStockItemRequest> Items);
public sealed record ReleaseStockItemRequest(Guid ProductId, int Quantity);
