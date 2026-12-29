using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    internal DbSet<ProductRow> Products => Set<ProductRow>();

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
