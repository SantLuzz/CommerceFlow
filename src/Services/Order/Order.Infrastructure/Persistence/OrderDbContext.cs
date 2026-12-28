using Microsoft.EntityFrameworkCore;

namespace Order.Infrastructure.Persistence;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    internal DbSet<OrderRow> Orders => Set<OrderRow>();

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
