using FluentMigrator.Runner;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using FluentValidation;
using Order.API.Endpoints;
using Order.Application.Orders.CreateOrder;
using Order.Application.Orders.GetOrderById;
using Order.Infrastructure;
using Order.Infrastructure.Migrations;
using Order.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var orderConnectionString = builder.Configuration.GetConnectionString("Order")
    ?? builder.Configuration["ORDER_DB_CONNECTION_STRING"]
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Order or ORDER_DB_CONNECTION_STRING.");

builder.Services.AddOrderInfrastructure(orderConnectionString, builder.Configuration);
builder.Services.AddScoped<IValidator<CreateOrderRequest>, CreateOrderRequestValidator>();
builder.Services.AddScoped<IValidator<GetOrderByIdRequest>, GetOrderByIdRequestValidator>();
builder.Services.AddScoped<CreateOrderUseCase>();
builder.Services.AddScoped<GetOrderByIdUseCase>();
builder.Services.AddFluentMigratorCore()
    .ConfigureRunner(runner => runner
        .AddPostgres()
        .WithGlobalConnectionString(orderConnectionString)
        .ScanIn(typeof(CreateOrderTables).Assembly).For.Migrations());

builder.Host.UseSerilog((context, config) =>
{
    config
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var databaseCreator = dbContext.GetService<IRelationalDatabaseCreator>();
    if (!await databaseCreator.ExistsAsync())
        await databaseCreator.CreateAsync();

    scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Order API v1"));
}

app.UseHttpsRedirection();
app.MapOrderEndpoints();

app.Run();
