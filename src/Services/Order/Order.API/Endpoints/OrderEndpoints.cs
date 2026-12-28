using CommerceFlow.Common.Http;
using Order.Application.Orders.CreateOrder;
using Order.Application.Orders.DTOs;
using Order.Application.Orders.GetOrderById;

namespace Order.API.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var orders = endpoints.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("", async (CreateOrderRequest request, CreateOrderUseCase useCase, CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(request, cancellationToken);
            return result.IsError
                ? ErrorOrHttpMapper.ToHttpResult(result.Errors)
                : Results.Created($"/orders/{result.Value.Id}", result.Value);
        })
        .WithName("CreateOrder")
        .WithSummary("Create a pending order")
        .Produces<OrderDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        orders.MapGet("/{id:guid}", async (Guid id, GetOrderByIdUseCase useCase, CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(new GetOrderByIdRequest(id), cancellationToken);
            return result.IsError ? ErrorOrHttpMapper.ToHttpResult(result.Errors) : Results.Ok(result.Value);
        })
        .WithName("GetOrderById")
        .WithSummary("Get an order by ID")
        .Produces<OrderDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }

}
