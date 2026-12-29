namespace Inventory.Domain;

public sealed class Product
{
    public Guid Id { get; }
    public string Sku { get; }
    public string Name { get; }
    public int AvailableQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }

    public Product(Guid id, string sku, string name, int availableQuantity, int reservedQuantity = 0)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Product ID cannot be empty.", nameof(id));

        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (availableQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(availableQuantity));

        if (reservedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(reservedQuantity));

        Id = id;
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        AvailableQuantity = availableQuantity;
        ReservedQuantity = reservedQuantity;
    }

    public void Reserve(int quantity)
    {
        EnsurePositive(quantity);

        if (quantity > AvailableQuantity)
            throw new InvalidOperationException("Insufficient available stock.");

        ReservedQuantity = checked(ReservedQuantity + quantity);
        AvailableQuantity -= quantity;
    }

    public void Release(int quantity)
    {
        EnsurePositive(quantity);

        if (quantity > ReservedQuantity)
            throw new InvalidOperationException("Cannot release more than reserved stock.");

        AvailableQuantity = checked(AvailableQuantity + quantity);
        ReservedQuantity -= quantity;
    }

    public void IncreaseStock(int quantity)
    {
        EnsurePositive(quantity);
        AvailableQuantity = checked(AvailableQuantity + quantity);
    }

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
    }
}
