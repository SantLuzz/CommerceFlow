using CommerceFlow.Common.Contracts;
using Order.Domain;

namespace Order.Application.Orders.DTOs;

public sealed record OrderDto(Guid Id, EOrderStatus Status, IReadOnlyList<OrderItemDto> Items) : IDto<Guid>
{
    internal static OrderDto FromDomain(Domain.Order order) => new(
        order.Id,
        order.Status,
        order.Items
            .Select(item => new OrderItemDto(item.ProductId, item.Quantity, item.UnitPrice))
            .ToList()
            .AsReadOnly());
}

public sealed record OrderItemDto(Guid ProductId, int Quantity, decimal UnitPrice);
