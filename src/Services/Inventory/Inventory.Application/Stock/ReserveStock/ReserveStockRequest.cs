namespace Inventory.Application.Stock.ReserveStock;

public sealed record ReserveStockRequest(Guid OrderId, IReadOnlyList<ReserveStockItemRequest> Items);
public sealed record ReserveStockItemRequest(Guid ProductId, int Quantity);
