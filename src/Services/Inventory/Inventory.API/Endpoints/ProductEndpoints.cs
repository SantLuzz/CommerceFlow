using CommerceFlow.Common.Http;
using Inventory.Application.Products.CreateProduct;
using Inventory.Application.Products.GetProductById;
using Inventory.Application.Products.IncreaseStock;
using Inventory.Application.Products.ListProducts;
using Inventory.Application.Stock;

namespace Inventory.API.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var products = endpoints.MapGroup("/products").WithTags("Products");

        products.MapPost("", async (CreateProductRequest request, CreateProductUseCase useCase, CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(request, cancellationToken);
            return result.IsError
                ? ErrorOrHttpMapper.ToHttpResult(result.Errors)
                : Results.Created($"/products/{result.Value.Id}", result.Value);
        })
        .WithName("CreateProduct")
        .WithSummary("Register a product with initial stock")
        .Produces<ProductDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        products.MapGet("/{id:guid}", async (Guid id, GetProductByIdUseCase useCase, CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(new GetProductByIdRequest(id), cancellationToken);
            return result.IsError ? ErrorOrHttpMapper.ToHttpResult(result.Errors) : Results.Ok(result.Value);
        })
        .WithName("GetProductById")
        .WithSummary("Get product availability")
        .Produces<ProductDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        products.MapGet("", async (ListProductsUseCase useCase, CancellationToken cancellationToken) =>
            Results.Ok(await useCase.ExecuteAsync(cancellationToken)))
        .WithName("ListProducts")
        .WithSummary("List products and availability")
        .Produces<IReadOnlyList<ProductDto>>()
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        products.MapPost("/{id:guid}/stock/increase", async (Guid id, IncreaseStockBody body, IncreaseStockUseCase useCase, CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(new IncreaseStockRequest(id, body.Quantity), cancellationToken);
            return result.IsError ? ErrorOrHttpMapper.ToHttpResult(result.Errors) : Results.Ok(result.Value);
        })
        .WithName("IncreaseStock")
        .WithSummary("Increase available stock")
        .Produces<ProductDto>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }
}

public sealed record IncreaseStockBody(int Quantity);
