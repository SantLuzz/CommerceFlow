using Inventory.Application.Abstractions;
using Inventory.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Inventory.Infrastructure.Persistence;

internal sealed class ProductRepository(InventoryDbContext dbContext) : IProductRepository
{
    private readonly Dictionary<Guid, long> _loadedVersions = [];

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await dbContext.Products.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return row is null ? null : FromRow(row);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await dbContext.Products.AsNoTracking()
                .OrderBy(x => x.Sku)
                .ToListAsync(cancellationToken))
            .Select(FromRow)
            .ToArray();

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default) =>
        (await dbContext.Products.AsNoTracking()
                .Where(x => ids.Contains(x.Id))
                .ToListAsync(cancellationToken))
            .Select(FromRow)
            .ToArray();

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default) =>
        dbContext.Products.AsNoTracking()
            .AnyAsync(x => x.Sku == sku, cancellationToken);

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        dbContext.Products.Add(new ProductRow
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            AvailableQuantity = product.AvailableQuantity,
            ReservedQuantity = product.ReservedQuantity,
            Version = 0
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateSkuException(product.Sku);
        }
    }

    public async Task SaveChangesAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        foreach (var product in products)
        {
            if (!_loadedVersions.TryGetValue(product.Id, out var version))
                throw new InvalidOperationException($"Product {product.Id} was not loaded by this repository instance.");

            var affected = await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE public.products SET available_quantity = {product.AvailableQuantity}, reserved_quantity = {product.ReservedQuantity}, version = version + 1 WHERE id = {product.Id} AND version = {version}",
                cancellationToken);

            if (affected != 1)
                throw new StockConcurrencyException();
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private Product FromRow(ProductRow row)
    {
        _loadedVersions[row.Id] = row.Version;
        return new Product(row.Id, row.Sku, row.Name, row.AvailableQuantity, row.ReservedQuantity);
    }
}
