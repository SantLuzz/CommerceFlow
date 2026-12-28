using Order.Domain;

namespace Order.Application.Abstractions;

public interface IOrderRepository
{
    Task AddAsync(Domain.Order order, CancellationToken cancellationToken = default);

    Task<Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
