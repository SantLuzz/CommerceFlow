using CommerceFlow.Messaging.RabbitMq.Messaging;
using CommerceFlow.Messaging.RabbitMq;
using Inventory.Application.Abstractions;
using Inventory.Infrastructure.Messaging;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IProductRepository, ProductRepository>();

        services.AddRabbitMqOptions<InventoryRabbitMqOptions>(configuration)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedQueueName),
                "RabbitMq:OrderCreatedQueueName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedBindingKey),
                "RabbitMq:OrderCreatedBindingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedDeadLetterExchangeName),
                "RabbitMq:OrderCreatedDeadLetterExchangeName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedDeadLetterQueueName),
                "RabbitMq:OrderCreatedDeadLetterQueueName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedDeadLetterRoutingKey),
                "RabbitMq:OrderCreatedDeadLetterRoutingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservedRoutingKey),
                "RabbitMq:StockReservedRoutingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockRejectedRoutingKey),
                "RabbitMq:StockRejectedRoutingKey is required.");

        services.AddSingleton<RabbitMqConnectionManager>(provider =>
            new RabbitMqConnectionManager(provider.GetRequiredService<IOptions<InventoryRabbitMqOptions>>().Value));
        services.AddHostedService<InventoryRabbitMqTopology>();

        return services;
    }
}
