using System.Collections.ObjectModel;

namespace Order.Domain;

public sealed class Order
{
    public Guid Id { get; }
    public EOrderStatus Status { get; private set; }
    public ReadOnlyCollection<OrderItem> Items { get; }

    public Order(Guid id, IEnumerable<OrderItem> items)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order ID cannot be empty.", nameof(id));

        ArgumentNullException.ThrowIfNull(items);

        var orderItems = items.ToList();

        if (orderItems.Count == 0)
            throw new ArgumentException("An order must contain at least one item.", nameof(items));

        if (orderItems.Any(item => item is null))
            throw new ArgumentException("Order items cannot be null.", nameof(items));

        Id = id;
        Items = orderItems.AsReadOnly();
        Status = EOrderStatus.Pending;
    }

    public void Confirm()
    {
        EnsurePending(EOrderStatus.Confirmed);
        Status = EOrderStatus.Confirmed;
    }

    public void Cancel()
    {
        EnsurePending(EOrderStatus.Cancelled);
        Status = EOrderStatus.Cancelled;
    }

    private void EnsurePending(EOrderStatus targetStatus)
    {
        if (Status != EOrderStatus.Pending)
            throw new InvalidOperationException($"Cannot change order status from {Status} to {targetStatus}.");
    }
}
