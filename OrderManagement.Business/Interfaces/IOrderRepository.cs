using OrderManagement.Business.Entities;
using OrderManagement.Business.Enums;

namespace OrderManagement.Business.Interfaces;

public interface IOrderRepository : IGenericRepository<Order>
{
    Task<Order?> GetOrderWithItemsAsync(int orderId);

    Task<List<Order>> GetOrdersByUserIdAsync(
        int userId, int page, int pageSize);

    Task<int> GetOrderCountByUserIdAsync(int userId);

    Task<List<Order>> GetAllOrdersAsync(int page, int pageSize);

    Task<int> GetAllOrdersCountAsync();

    // New method
    Task<bool> TryMarkAsCancelledAsync(int orderId);
    Task<bool> TryUpdateStatusAsync(
    int orderId,
    OrderStatus currentStatus,
    OrderStatus newStatus);
}