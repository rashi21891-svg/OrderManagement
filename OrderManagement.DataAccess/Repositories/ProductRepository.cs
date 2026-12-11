using Microsoft.EntityFrameworkCore;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Interfaces;
using OrderManagement.DataAccess.Context;

namespace OrderManagement.DataAccess.Repositories;

public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(OrderDbContext context) : base(context)
    {
    }

    public async Task<List<Product>> GetAvailableProductsAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.StockQuantity > 0)
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<bool> TryDecreaseStockAsync(
        int productId,
        int quantity)
    {
        var affectedRows = await _dbSet
            .Where(x => x.Id == productId &&
                        x.StockQuantity >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.StockQuantity,
                    x => x.StockQuantity - quantity));

        return affectedRows == 1;
    }
    public async Task RestoreStockAsync(int productId, int quantity)
    {
        await _dbSet
            .Where(x => x.Id == productId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.StockQuantity,
                    x => x.StockQuantity + quantity));
    }
}