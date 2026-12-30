using ErrorOr;
using CommerceFlow.Common.Contracts.Integrations.Events;
using CommerceFlow.Order.Application.Abstractions;
using Order.Application.Abstractions;
using Order.Application.Orders.CreateOrder;
using Order.Application.Orders.GetOrderById;
using Order.Application.Orders.DTOs;
using Order.Domain;
using Xunit;

namespace Order.UnitTests;

public class OrderApplicationTests
{
    [Fact]
    public async Task CreatePersistsPendingOrderAndReturnsDto()
    {
        var repository = new FakeOrderRepository();
        var publisher = new FakeOrderEventPublisher(repository);
        var useCase = new CreateOrderUseCase(repository, new CreateOrderRequestValidator(), publisher);
        var productId = Guid.NewGuid();
        var request = new CreateOrderRequest([new CreateOrderItemRequest(productId, 2, 15.50m)]);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(request, cancellation.Token);

        Assert.False(result.IsError);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal(EOrderStatus.Pending, result.Value.Status);
        Assert.Equal(new OrderItemDto(productId, 2, 15.50m), Assert.Single(result.Value.Items));
        Assert.Equal(productId, result.Value.Items[0].ProductId);
        Assert.Equal(1, repository.AddCount);
        Assert.Equal(cancellation.Token, repository.LastAddToken);
        Assert.Same(repository.SavedOrder, await repository.GetByIdAsync(result.Value.Id));
        Assert.Equal(1, publisher.PublishCount);
        Assert.True(publisher.OrderWasSavedWhenPublished);
        Assert.Equal(cancellation.Token, publisher.LastToken);
        var published = Assert.IsType<OrderCreated>(publisher.PublishedEvent);
        Assert.NotEqual(Guid.Empty, published.EventId);
        Assert.NotEqual(default, published.OccurredAt);
        Assert.Equal(result.Value.Id, published.OrderId);
        Assert.Equal(new OrderCreatedItem(productId, 2), Assert.Single(published.Items));
    }

    [Fact]
    public async Task CreatePreservesMultipleItemsAndTheirOrder()
    {
        var repository = new FakeOrderRepository();
        var publisher = new FakeOrderEventPublisher(repository);
        var useCase = new CreateOrderUseCase(repository, new CreateOrderRequestValidator(), publisher);
        var firstProduct = Guid.NewGuid();
        var secondProduct = Guid.NewGuid();

        var result = await useCase.ExecuteAsync(new CreateOrderRequest(
            [new(firstProduct, 1, 0m), new(secondProduct, 4, 12.75m)]));

        Assert.False(result.IsError);
        Assert.Equal([firstProduct, secondProduct], result.Value.Items.Select(item => item.ProductId));
        Assert.Equal([1, 4], result.Value.Items.Select(item => item.Quantity));
        Assert.Equal([0m, 12.75m], result.Value.Items.Select(item => item.UnitPrice));
        Assert.NotNull(repository.SavedOrder);
        Assert.Equal([firstProduct, secondProduct], repository.SavedOrder.Items.Select(item => item.ProductId));
        Assert.Equal([new OrderCreatedItem(firstProduct, 1), new OrderCreatedItem(secondProduct, 4)], publisher.PublishedEvent!.Items);
    }

    [Fact]
    public async Task CreateDoesNotTurnRepositoryFailureIntoAValidationError()
    {
        var repository = new FailingOrderRepository();
        var publisher = new FakeOrderEventPublisher();
        var useCase = new CreateOrderUseCase(repository, new CreateOrderRequestValidator(), publisher);
        var request = new CreateOrderRequest([new(Guid.NewGuid(), 1, 1m)]);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.ExecuteAsync(request));

        Assert.Equal("Persistence failed.", failure.Message);
        Assert.Equal(0, publisher.PublishCount);
    }

    [Fact]
    public async Task CreatePropagatesPublicationFailureAfterPersistingOrder()
    {
        var repository = new FakeOrderRepository();
        var publisher = new FakeOrderEventPublisher(repository) { Failure = new InvalidOperationException("Publication failed.") };
        var useCase = new CreateOrderUseCase(repository, new CreateOrderRequestValidator(), publisher);
        var request = new CreateOrderRequest([new(Guid.NewGuid(), 1, 1m)]);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => useCase.ExecuteAsync(request));

        Assert.Same(publisher.Failure, failure);
        Assert.Equal(1, repository.AddCount);
        Assert.True(publisher.OrderWasSavedWhenPublished);
        Assert.Equal(repository.SavedOrder!.Id, publisher.PublishedEvent!.OrderId);
    }

    [Fact]
    public async Task CreateRejectsInvalidInputBeforePersistence()
    {
        var repository = new FakeOrderRepository();
        var publisher = new FakeOrderEventPublisher(repository);
        var useCase = new CreateOrderUseCase(repository, new CreateOrderRequestValidator(), publisher);
        var productId = Guid.NewGuid();
        var invalidRequests = new (CreateOrderRequest Request, string PropertyName)[]
        {
            (new([]), "Items"),
            (new(null!), "Items"),
            (new([null!]), "Items[0]"),
            (new([new(Guid.Empty, 1, 10m)]), "Items[0].ProductId"),
            (new([new(productId, 0, 10m)]), "Items[0].Quantity"),
            (new([new(productId, 1, -1m)]), "Items[0].UnitPrice")
        };

        var nullResult = await useCase.ExecuteAsync(null!);
        Assert.True(nullResult.IsError);
        Assert.Equal(ErrorType.Validation, Assert.Single(nullResult.Errors).Type);
        Assert.Equal("Request", Assert.Single(nullResult.Errors).Code);

        foreach (var (request, propertyName) in invalidRequests)
        {
            var result = await useCase.ExecuteAsync(request);
            Assert.True(result.IsError);
            Assert.Contains(result.Errors, error => error.Type == ErrorType.Validation && error.Code == propertyName);
        }

        var multipleErrors = await useCase.ExecuteAsync(new CreateOrderRequest(
            [new CreateOrderItemRequest(Guid.Empty, 0, -1m)]));
        Assert.True(multipleErrors.IsError);
        Assert.Equal(3, multipleErrors.Errors.Count);
        Assert.Equal(0, repository.AddCount);
        Assert.Equal(0, publisher.PublishCount);
    }

    [Fact]
    public async Task GetReturnsOrderDtoWhenFound()
    {
        var repository = new FakeOrderRepository();
        var order = new Domain.Order(Guid.NewGuid(), [new OrderItem(Guid.NewGuid(), 3, 20m)]);
        order.Confirm();
        await repository.AddAsync(order);
        var useCase = new GetOrderByIdUseCase(repository, new GetOrderByIdRequestValidator());
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(new GetOrderByIdRequest(order.Id), cancellation.Token);

        Assert.False(result.IsError);
        Assert.Equal(order.Id, result.Value.Id);
        Assert.Equal(EOrderStatus.Confirmed, result.Value.Status);
        Assert.Equal(new OrderItemDto(order.Items[0].ProductId, 3, 20m), Assert.Single(result.Value.Items));
        Assert.Equal(cancellation.Token, repository.LastGetToken);
    }

    [Fact]
    public async Task GetReturnsNotFoundWhenOrderDoesNotExist()
    {
        var repository = new FakeOrderRepository();
        var useCase = new GetOrderByIdUseCase(repository, new GetOrderByIdRequestValidator());

        var result = await useCase.ExecuteAsync(new GetOrderByIdRequest(Guid.NewGuid()));

        Assert.True(result.IsError);
        Assert.Equal(ErrorType.NotFound, Assert.Single(result.Errors).Type);
        Assert.Equal("Order.NotFound", Assert.Single(result.Errors).Code);
        Assert.Equal(1, repository.GetCount);
    }

    [Fact]
    public async Task GetRejectsEmptyIdBeforeQueryingRepository()
    {
        var repository = new FakeOrderRepository();
        var useCase = new GetOrderByIdUseCase(repository, new GetOrderByIdRequestValidator());

        var result = await useCase.ExecuteAsync(new GetOrderByIdRequest(Guid.Empty));
        var nullResult = await useCase.ExecuteAsync(null!);

        Assert.Equal(0, repository.GetCount);
        Assert.True(result.IsError);
        Assert.Equal(ErrorType.Validation, Assert.Single(result.Errors).Type);
        Assert.Equal("Id", Assert.Single(result.Errors).Code);
        Assert.True(nullResult.IsError);
        Assert.Equal("Request", Assert.Single(nullResult.Errors).Code);
    }

    private sealed class FakeOrderEventPublisher(FakeOrderRepository? repository = null) : IOrderEventPublisher
    {
        public int PublishCount { get; private set; }
        public OrderCreated? PublishedEvent { get; private set; }
        public CancellationToken LastToken { get; private set; }
        public bool OrderWasSavedWhenPublished { get; private set; }
        public Exception? Failure { get; init; }

        public Task PublishOrderCreatedEventAsync(OrderCreated orderCreated, CancellationToken cancellationToken = default)
        {
            PublishCount++;
            PublishedEvent = orderCreated;
            LastToken = cancellationToken;
            OrderWasSavedWhenPublished = repository?.SavedOrder?.Id == orderCreated.OrderId;
            return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
        }
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        private readonly Dictionary<Guid, Domain.Order> _orders = [];

        public int AddCount { get; private set; }
        public int GetCount { get; private set; }
        public CancellationToken LastAddToken { get; private set; }
        public CancellationToken LastGetToken { get; private set; }
        public Domain.Order? SavedOrder { get; private set; }

        public Task AddAsync(Domain.Order order, CancellationToken cancellationToken = default)
        {
            AddCount++;
            LastAddToken = cancellationToken;
            SavedOrder = order;
            _orders.Add(order.Id, order);
            return Task.CompletedTask;
        }

        public Task<Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            GetCount++;
            LastGetToken = cancellationToken;
            _orders.TryGetValue(id, out var order);
            return Task.FromResult(order);
        }
    }

    private sealed class FailingOrderRepository : IOrderRepository
    {
        public Task AddAsync(Domain.Order order, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Persistence failed.");

        public Task<Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Domain.Order?>(null);
    }
}
