using Microsoft.EntityFrameworkCore;
using Order.Application.Abstractions;
using Order.Domain;

namespace Order.Infrastructure.Persistence;

internal sealed class OrderRepository(OrderDbContext dbContext) : IOrderRepository
{
    public async Task AddAsync(Domain.Order order, CancellationToken cancellationToken = default)
    {
        var row = new OrderRow
        {
            Id = order.Id,
            Status = order.Status.ToString(),
            Items = order.Items.Select((item, index) => new OrderItemRow
            {
                OrderId = order.Id,
                LineNumber = index + 1,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList()
        };

        dbContext.Orders.Add(row);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await dbContext.Orders.AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (row is null)
            return null;

        var items = row.Items.OrderBy(x => x.LineNumber)
            .Select(x => new OrderItem(x.ProductId, x.Quantity, x.UnitPrice));
        var order = new Domain.Order(row.Id, items);

        switch (row.Status)
        {
            case nameof(EOrderStatus.Pending):
                break;
            case nameof(EOrderStatus.Confirmed):
                order.Confirm();
                break;
            case nameof(EOrderStatus.Cancelled):
                order.Cancel();
                break;
            default:
                throw new InvalidOperationException($"Unknown order status '{row.Status}' in database.");
        }

        return order;
    }
}
