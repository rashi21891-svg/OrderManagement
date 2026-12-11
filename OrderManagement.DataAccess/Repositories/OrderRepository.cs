
using Microsoft.EntityFrameworkCore;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Enums;
using OrderManagement.Business.Interfaces;
using OrderManagement.DataAccess.Context;

namespace OrderManagement.DataAccess.Repositories;

public class OrderRepository
    : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(OrderDbContext context)
        : base(context)
    {
    }

    public async Task<Order?> GetOrderWithItemsAsync(int orderId)
    {
        return await _dbSet
            .Include(x => x.User)
            .Include(x => x.OrderItems)
                .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == orderId);
    }

    public async Task<List<Order>> GetOrdersByUserIdAsync(
        int userId,
        int page,
        int pageSize)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetOrderCountByUserIdAsync(int userId)
    {
        return await _dbSet
            .CountAsync(x => x.UserId == userId);
    }
    public async Task<bool> TryMarkAsCancelledAsync(int orderId)
    {
        var affectedRows = await _dbSet
            .Where(x =>
                x.Id == orderId &&
                (x.Status == OrderStatus.Pending ||
                 x.Status == OrderStatus.Confirmed))
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.Status,
                    OrderStatus.Cancelled));

        return affectedRows == 1;
    }
    public async Task<List<Order>> GetAllOrdersAsync(
    int page,
    int pageSize)
    {
        return await _dbSet
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetAllOrdersCountAsync()
    {
        return await _dbSet.CountAsync();
    }
    public async Task<bool> TryUpdateStatusAsync(
    int orderId,
    OrderStatus currentStatus,
    OrderStatus newStatus)
    {
        var affectedRows = await _dbSet
            .Where(x =>
                x.Id == orderId &&
                x.Status == currentStatus)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.Status,
                    newStatus));

        return affectedRows == 1;
    }
}
