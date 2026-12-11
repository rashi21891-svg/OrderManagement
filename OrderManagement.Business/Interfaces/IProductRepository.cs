using OrderManagement.Business.Entities;

namespace OrderManagement.Business.Interfaces;

public interface IProductRepository : IGenericRepository<Product>
{
    Task<List<Product>> GetAvailableProductsAsync();

    Task<bool> TryDecreaseStockAsync(int productId, int quantity);
    Task RestoreStockAsync(int productId, int quantity);
}