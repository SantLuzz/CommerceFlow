using Inventory.Domain;
using Xunit;

namespace Inventory.UnitTests;

public class ProductTests
{
    [Fact]
    public void ConstructorValidatesIdentityAndQuantities()
    {
        Assert.Throws<ArgumentException>(() => new Product(Guid.Empty, "A", "Name", 1));
        Assert.Throws<ArgumentException>(() => new Product(Guid.NewGuid(), " ", "Name", 1));
        Assert.Throws<ArgumentException>(() => new Product(Guid.NewGuid(), "A", " ", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Product(Guid.NewGuid(), "A", "Name", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Product(Guid.NewGuid(), "A", "Name", 1, -1));
        Assert.Equal("ABC", new Product(Guid.NewGuid(), " abc ", "Name", 1).Sku);
    }

    [Fact]
    public void ReserveMovesOnlyAvailableQuantity()
    {
        var product = NewProduct(5);
        product.Reserve(3);
        Assert.Equal(2, product.AvailableQuantity);
        Assert.Equal(3, product.ReservedQuantity);
    }

    [Fact]
    public void InsufficientStockRejectsWithoutChangingEitherQuantity()
    {
        var product = NewProduct(2);
        Assert.Throws<InvalidOperationException>(() => product.Reserve(3));
        Assert.Equal(2, product.AvailableQuantity);
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public void ReleaseRestoresAvailableStock()
    {
        var product = NewProduct(5);
        product.Reserve(3);
        product.Release(2);
        Assert.Equal(4, product.AvailableQuantity);
        Assert.Equal(1, product.ReservedQuantity);
    }

    [Fact]
    public void ReleaseCannotExceedReservedQuantity()
    {
        var product = NewProduct(5);
        product.Reserve(2);
        Assert.Throws<InvalidOperationException>(() => product.Release(3));
        Assert.Equal(3, product.AvailableQuantity);
        Assert.Equal(2, product.ReservedQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AllQuantityOperationsRejectNonpositiveAmounts(int quantity)
    {
        var product = NewProduct(5);
        Assert.Throws<ArgumentOutOfRangeException>(() => product.Reserve(quantity));
        Assert.Throws<ArgumentOutOfRangeException>(() => product.Release(quantity));
        Assert.Throws<ArgumentOutOfRangeException>(() => product.IncreaseStock(quantity));
        Assert.Equal(5, product.AvailableQuantity);
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public void IncreaseAddsToAvailableOnly()
    {
        var product = NewProduct(5);
        product.Reserve(2);
        product.IncreaseStock(4);
        Assert.Equal(7, product.AvailableQuantity);
        Assert.Equal(2, product.ReservedQuantity);
    }

    private static Product NewProduct(int available) => new(Guid.NewGuid(), "SKU", "Name", available);
}
