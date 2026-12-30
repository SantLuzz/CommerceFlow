using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    internal DbSet<ProductRow> Products => Set<ProductRow>();
    internal DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    internal DbSet<StockReservation> StockReservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductRow>(product =>
        {
            product.ToTable("products", "public");
            product.HasKey(x => x.Id);
            product.Property(x => x.Id).HasColumnName("id");
            product.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(64).IsRequired();
            product.HasIndex(x => x.Sku).IsUnique();
            product.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            product.Property(x => x.AvailableQuantity).HasColumnName("available_quantity").IsRequired();
            product.Property(x => x.ReservedQuantity).HasColumnName("reserved_quantity").IsRequired();
            product.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken().IsRequired();
        });

        modelBuilder.Entity<ProcessedMessage>(message =>
        {
            message.ToTable("processed_messages", "public");
            message.HasKey(x => x.EventId);
            message.Property(x => x.EventId).HasColumnName("event_id").ValueGeneratedNever();
            message.Property(x => x.OrderId).HasColumnName("order_id");
            message.Property(x => x.EventType).HasColumnName("event_type").IsRequired();
            message.Property(x => x.ProcessedAt).HasColumnName("processed_at").HasColumnType("timestamp with time zone");
            message.HasIndex(x => x.OrderId).HasDatabaseName("ix_processed_messages_order_id");
        });

        modelBuilder.Entity<StockReservation>(reservation =>
        {
            reservation.ToTable("stock_reservations", "public", table =>
                table.HasCheckConstraint("ck_stock_reservations_status", "status IN ('Reserved', 'Rejected')"));
            reservation.HasKey(x => x.OrderId);
            reservation.Property(x => x.OrderId).HasColumnName("order_id").ValueGeneratedNever();
            reservation.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasColumnType("text");
            reservation.Property(x => x.Reason).HasColumnName("reason").HasColumnType("text");
            reservation.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        });
    }
}

internal sealed class ProductRow
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int AvailableQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public long Version { get; set; }
}

internal sealed class ProcessedMessage
{
    public required Guid EventId { get; init; }
    public required Guid OrderId { get; init; }
    public required string EventType { get; init; }
    public required DateTimeOffset ProcessedAt { get; init; }
}

internal sealed class StockReservation
{
    public required Guid OrderId { get; init; }
    public required EStockReservationStatus Status { get; init; }
    public string? Reason { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

internal enum EStockReservationStatus
{
    Reserved,
    Rejected
}
