using FluentMigrator.Runner;
using FluentValidation;
using Inventory.API.Endpoints;
using Inventory.Application.Products.CreateProduct;
using Inventory.Application.Products.GetProductById;
using Inventory.Application.Products.IncreaseStock;
using Inventory.Application.Products.ListProducts;
using Inventory.Application.Stock.ReleaseStock;
using Inventory.Application.Stock.ReserveStock;
using Inventory.Infrastructure;
using Inventory.Infrastructure.Migrations;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Inventory")
    ?? builder.Configuration["INVENTORY_DB_CONNECTION_STRING"]
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Inventory or INVENTORY_DB_CONNECTION_STRING.");

builder.Services.AddInventoryInfrastructure(connectionString, builder.Configuration);
builder.Services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
builder.Services.AddScoped<IValidator<GetProductByIdRequest>, GetProductByIdRequestValidator>();
builder.Services.AddScoped<IValidator<IncreaseStockRequest>, IncreaseStockRequestValidator>();
builder.Services.AddScoped<IValidator<ReserveStockRequest>, ReserveStockRequestValidator>();
builder.Services.AddScoped<IValidator<ReleaseStockRequest>, ReleaseStockRequestValidator>();
builder.Services.AddScoped<CreateProductUseCase>();
builder.Services.AddScoped<GetProductByIdUseCase>();
builder.Services.AddScoped<ListProductsUseCase>();
builder.Services.AddScoped<IncreaseStockUseCase>();
builder.Services.AddScoped<ReserveStockUseCase>();
builder.Services.AddScoped<ReleaseStockUseCase>();
builder.Services.AddFluentMigratorCore()
    .ConfigureRunner(runner => runner
        .AddPostgres()
        .WithGlobalConnectionString(connectionString)
        .ScanIn(typeof(CreateInventoryProducts).Assembly).For.Migrations());

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var databaseCreator = dbContext.GetService<IRelationalDatabaseCreator>();
    if (!await databaseCreator.ExistsAsync())
        await databaseCreator.CreateAsync();

    scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Inventory API v1"));
}

app.UseHttpsRedirection();
app.MapProductEndpoints();

app.Run();
