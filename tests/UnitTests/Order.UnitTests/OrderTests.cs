using Order.Domain;
using Xunit;

namespace Order.UnitTests;

public class OrderTests
{
    [Fact]
    public void NewOrderStartsPendingAndKeepsItsItems()
    {
        var item = NewItem();
        var source = new List<OrderItem> { item };
        var id = Guid.NewGuid();

        var order = new Order.Domain.Order(id, source);
        source.Clear();

        Assert.Equal(id, order.Id);
        Assert.Equal(EOrderStatus.Pending, order.Status);
        Assert.Equal(item, Assert.Single(order.Items));
    }

    [Fact]
    public void OrderItemsCannotBeChangedFromOutsideTheAggregate()
    {
        var order = NewOrder();
        var items = (IList<OrderItem>)order.Items;

        Assert.Throws<NotSupportedException>(() => items[0] = NewItem());
        Assert.Throws<NotSupportedException>(() => items.Add(NewItem()));
        Assert.Single(order.Items);
    }

    [Fact]
    public void OrderRequiresValidIdAndAtLeastOneItem()
    {
        Assert.Throws<ArgumentException>(() => new Order.Domain.Order(Guid.Empty, [NewItem()]));
        Assert.Throws<ArgumentNullException>(() => new Order.Domain.Order(Guid.NewGuid(), null!));
        Assert.Throws<ArgumentException>(() => new Order.Domain.Order(Guid.NewGuid(), []));
        Assert.Throws<ArgumentException>(() => new Order.Domain.Order(Guid.NewGuid(), [null!]));
    }

    [Fact]
    public void ItemRequiresValidProductQuantityAndPrice()
    {
        Assert.Throws<ArgumentException>(() => new OrderItem(Guid.Empty, 1, 10m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(Guid.NewGuid(), 0, 10m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(Guid.NewGuid(), -1, 10m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(Guid.NewGuid(), 1, -0.01m));

        var freeItem = new OrderItem(Guid.NewGuid(), 1, 0m);
        Assert.Equal(0m, freeItem.UnitPrice);
    }

    [Fact]
    public void PendingOrderCanBeConfirmed()
    {
        var order = NewOrder();

        order.Confirm();

        Assert.Equal(EOrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void PendingOrderCanBeCancelled()
    {
        var order = NewOrder();

        order.Cancel();

        Assert.Equal(EOrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void ConfirmedOrderCannotChangeStatus()
    {
        var order = NewOrder();
        order.Confirm();

        Assert.Throws<InvalidOperationException>(order.Confirm);
        Assert.Throws<InvalidOperationException>(order.Cancel);
        Assert.Equal(EOrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void CancelledOrderCannotChangeStatus()
    {
        var order = NewOrder();
        order.Cancel();

        Assert.Throws<InvalidOperationException>(order.Confirm);
        Assert.Throws<InvalidOperationException>(order.Cancel);
        Assert.Equal(EOrderStatus.Cancelled, order.Status);
    }

    private static Order.Domain.Order NewOrder() => new(Guid.NewGuid(), [NewItem()]);

    private static OrderItem NewItem() => new(Guid.NewGuid(), 2, 10m);
}
