namespace Inventory.Application.Abstractions;

public sealed class DuplicateSkuException : Exception
{
    public DuplicateSkuException(string sku) : base($"SKU '{sku}' already exists.") { }
}

public sealed class StockConcurrencyException : Exception
{
    public StockConcurrencyException() : base("Stock changed concurrently. Retry the operation.") { }
}
