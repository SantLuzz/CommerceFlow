using CommerceFlow.Messaging.RabbitMq.Messaging;
using CommerceFlow.Order.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Order.Application.Abstractions;
using Order.Infrastructure.Messaging;
using Order.Infrastructure.Persistence;
using CommerceFlow.Messaging.RabbitMq;

namespace Order.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IOrderRepository, OrderRepository>();

        services.AddRabbitMqOptions<OrderRabbitMqOptions>(configuration)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.OrderCreatedRoutingKey),
                "RabbitMq:OrderCreatedRoutingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservationResultQueueName),
                "RabbitMq:StockReservationResultQueueName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservationResultDeadLetterExchangeName),
                "RabbitMq:StockReservationResultDeadLetterExchangeName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservationResultDeadLetterQueueName),
                "RabbitMq:StockReservationResultDeadLetterQueueName is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservationResultDeadLetterRoutingKey),
                "RabbitMq:StockReservationResultDeadLetterRoutingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockReservedBindingKey),
                "RabbitMq:StockReservedBindingKey is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.StockRejectedBindingKey),
                "RabbitMq:StockRejectedBindingKey is required.");

        //services
        services.AddSingleton<RabbitMqConnectionManager>(provider =>
            new RabbitMqConnectionManager(
                provider.GetRequiredService<IOptions<OrderRabbitMqOptions>>().Value));
        services.AddScoped<IOrderEventPublisher, RabbitMqOrderEventPublisher>();
        services.AddHostedService<OrderRabbitMqTopology>();

        return services;
    }
}
