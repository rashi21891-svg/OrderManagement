using Microsoft.EntityFrameworkCore.Storage;
using OrderManagement.Business.Interfaces;
using OrderManagement.DataAccess.Context;

namespace OrderManagement.DataAccess.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly OrderDbContext _context;

    public IUserRepository Users { get; }
    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }

    public UnitOfWork(
        OrderDbContext context,
        IUserRepository users,
        IProductRepository products,
        IOrderRepository orders)
    {
        _context = context;
        Users = users;
        Products = products;
        Orders = orders;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task ExecuteInTransactionAsync(Func<Task> operation)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            await operation();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<Task<T>> operation)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var result = await operation();

            await transaction.CommitAsync();

            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}