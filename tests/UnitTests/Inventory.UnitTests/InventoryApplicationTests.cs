using ErrorOr;
using Inventory.Application.Abstractions;
using Inventory.Application.Products.CreateProduct;
using Inventory.Application.Products.GetProductById;
using Inventory.Application.Products.IncreaseStock;
using Inventory.Application.Products.ListProducts;
using Inventory.Application.Stock.ReleaseStock;
using Inventory.Application.Stock.ReserveStock;
using Inventory.Domain;
using Xunit;

namespace Inventory.UnitTests;

public class InventoryApplicationTests
{
    [Fact]
    public async Task CreateGetListAndIncreaseStock()
    {
        var repository = new FakeRepository();
        var created = await new CreateProductUseCase(repository, new CreateProductRequestValidator())
            .ExecuteAsync(new CreateProductRequest(" sku-1 ", "Example", 3));

        Assert.False(created.IsError);
        Assert.Equal("SKU-1", created.Value.Sku);
        Assert.Equal(3, created.Value.AvailableQuantity);

        var duplicate = await new CreateProductUseCase(repository, new CreateProductRequestValidator())
            .ExecuteAsync(new CreateProductRequest("sku-1", "Other", 1));

        Assert.Equal(ErrorType.Conflict, Assert.Single(duplicate.Errors).Type);

        var increased = await new IncreaseStockUseCase(repository, new IncreaseStockRequestValidator())
            .ExecuteAsync(new IncreaseStockRequest(created.Value.Id, 2));

        Assert.Equal(5, increased.Value.AvailableQuantity);

        var loaded = await new GetProductByIdUseCase(repository, new GetProductByIdRequestValidator())
            .ExecuteAsync(new GetProductByIdRequest(created.Value.Id));

        Assert.Equal(5, loaded.Value.AvailableQuantity);
        Assert.Single(await new ListProductsUseCase(repository).ExecuteAsync());
    }

    [Fact]
    public async Task ReserveMovesEveryRequestedProduct()
    {
        var first = NewProduct(5);
        var second = NewProduct(4);
        var repository = new FakeRepository(first, second);
        using var cancellation = new CancellationTokenSource();
        var result = await new ReserveStockUseCase(repository, new ReserveStockRequestValidator())
            .ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(first.Id, 2), new(second.Id, 3)]), cancellation.Token);

        Assert.False(result.IsError);
        Assert.Equal(1, repository.SaveCount);
        Assert.Equal(cancellation.Token, repository.LastSaveToken);
        Assert.Equal(3, (await repository.GetByIdAsync(first.Id))!.AvailableQuantity);
        Assert.Equal(3, (await repository.GetByIdAsync(second.Id))!.ReservedQuantity);
    }

    [Fact]
    public async Task InsufficientLaterItemRejectsWholeOrderWithoutSaving()
    {
        var first = NewProduct(5);
        var second = NewProduct(1);
        var repository = new FakeRepository(first, second);
        var result = await new ReserveStockUseCase(repository, new ReserveStockRequestValidator())
            .ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(first.Id, 2), new(second.Id, 2)]));

        Assert.Equal(ErrorType.Conflict, Assert.Single(result.Errors).Type);
        Assert.Equal(0, repository.SaveCount);
        Assert.Equal(5, (await repository.GetByIdAsync(first.Id))!.AvailableQuantity);
        Assert.Equal(0, (await repository.GetByIdAsync(first.Id))!.ReservedQuantity);
    }

    [Fact]
    public async Task MissingOrDuplicateProductsRejectBeforeSaving()
    {
        var first = NewProduct(5);
        var repository = new FakeRepository(first);
        var useCase = new ReserveStockUseCase(repository, new ReserveStockRequestValidator());
        var missing = await useCase.ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(first.Id, 1), new(Guid.NewGuid(), 1)]));
        var duplicate = await useCase.ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(first.Id, 1), new(first.Id, 1)]));

        Assert.Equal(ErrorType.NotFound, Assert.Single(missing.Errors).Type);
        Assert.Contains(duplicate.Errors, error => error.Type == ErrorType.Validation);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task ReleaseRejectsWholeBatchWhenLaterItemExceedsReserved()
    {
        var first = NewProduct(5);
        var second = NewProduct(5);
        first.Reserve(2);
        second.Reserve(1);
        var repository = new FakeRepository(first, second);
        var result = await new ReleaseStockUseCase(repository, new ReleaseStockRequestValidator())
            .ExecuteAsync(new ReleaseStockRequest([new(first.Id, 2), new(second.Id, 2)]));

        Assert.Equal(ErrorType.Conflict, Assert.Single(result.Errors).Type);
        Assert.Equal(0, repository.SaveCount);
        Assert.Equal(2, (await repository.GetByIdAsync(first.Id))!.ReservedQuantity);
    }

    [Fact]
    public async Task ReleaseReturnsReservedStockToAvailable()
    {
        var product = NewProduct(5);
        product.Reserve(2);
        var repository = new FakeRepository(product);
        var result = await new ReleaseStockUseCase(repository, new ReleaseStockRequestValidator())
            .ExecuteAsync(new ReleaseStockRequest([new(product.Id, 2)]));

        Assert.False(result.IsError);
        Assert.Equal(5, (await repository.GetByIdAsync(product.Id))!.AvailableQuantity);
        Assert.Equal(0, (await repository.GetByIdAsync(product.Id))!.ReservedQuantity);
    }

    [Fact]
    public async Task InvalidInputDoesNotReachPersistence()
    {
        var repository = new FakeRepository();
        var reserve = await new ReserveStockUseCase(repository, new ReserveStockRequestValidator())
            .ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(Guid.NewGuid(), 0)]));
        var create = await new CreateProductUseCase(repository, new CreateProductRequestValidator())
            .ExecuteAsync(new CreateProductRequest(" ", "Name", -1));
        var increase = await new IncreaseStockUseCase(repository, new IncreaseStockRequestValidator())
            .ExecuteAsync(new IncreaseStockRequest(Guid.NewGuid(), 0));

        Assert.True(reserve.IsError);
        Assert.True(create.IsError);
        Assert.True(increase.IsError);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task ConcurrencyConflictReturnsConflictWithoutPartialPersistence()
    {
        var product = NewProduct(5);
        var repository = new FakeRepository(product) { FailOnSave = true };
        var result = await new ReserveStockUseCase(repository, new ReserveStockRequestValidator())
            .ExecuteAsync(new ReserveStockRequest(Guid.NewGuid(), [new(product.Id, 2)]));

        Assert.Equal(ErrorType.Conflict, Assert.Single(result.Errors).Type);
        Assert.Equal(5, (await repository.GetByIdAsync(product.Id))!.AvailableQuantity);
    }

    private static Product NewProduct(int quantity) => new(Guid.NewGuid(), Guid.NewGuid().ToString("N"), "Name", quantity);

    private sealed class FakeRepository(params Product[] products) : IProductRepository
    {
        private readonly Dictionary<Guid, Product> _saved = products.ToDictionary(x => x.Id, Clone);

        public int SaveCount { get; private set; }
        public CancellationToken LastSaveToken { get; private set; }
        public bool FailOnSave { get; set; }

        public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_saved.TryGetValue(id, out var product) ? Clone(product) : null);

        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Product>>(_saved.Values.Select(Clone).ToArray());

        public Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Product>>(_saved.Values.Where(x => ids.Contains(x.Id)).Select(Clone).ToArray());

        public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default) =>
            Task.FromResult(_saved.Values.Any(x => x.Sku == sku));

        public Task AddAsync(Product product, CancellationToken cancellationToken = default)
        {
            if (_saved.Values.Any(x => x.Sku == product.Sku))
                throw new DuplicateSkuException(product.Sku);

            _saved.Add(product.Id, Clone(product));
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            LastSaveToken = cancellationToken;

            if (FailOnSave)
                throw new StockConcurrencyException();

            foreach (var product in products)
                _saved[product.Id] = Clone(product);

            return Task.CompletedTask;
        }

        private static Product Clone(Product product) =>
            new(product.Id, product.Sku, product.Name, product.AvailableQuantity, product.ReservedQuantity);
    }
}
