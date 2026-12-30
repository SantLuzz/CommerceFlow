using Microsoft.EntityFrameworkCore;

namespace Order.Infrastructure.Persistence;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    internal DbSet<OrderRow> Orders => Set<OrderRow>();
    internal DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRow>(order =>
        {
            order.ToTable("orders", "public");
            order.HasKey(x => x.Id);
            order.Property(x => x.Id).HasColumnName("id");
            order.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            order.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<OrderItemRow>(item =>
        {
            item.ToTable("order_items", "public");
            item.HasKey(x => new { x.OrderId, x.LineNumber });
            item.Property(x => x.OrderId).HasColumnName("order_id");
            item.Property(x => x.LineNumber).HasColumnName("line_number");
            item.Property(x => x.ProductId).HasColumnName("product_id");
            item.Property(x => x.Quantity).HasColumnName("quantity");
            item.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric");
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
    }
}

internal sealed class OrderRow
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<OrderItemRow> Items { get; set; } = [];
}

internal sealed class OrderItemRow
{
    public Guid OrderId { get; set; }
    public int LineNumber { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

internal sealed class ProcessedMessage
{
    public required Guid EventId { get; init; }
    public required Guid OrderId { get; init; }
    public required string EventType { get; init; }
    public required DateTimeOffset ProcessedAt { get; init; }
}
