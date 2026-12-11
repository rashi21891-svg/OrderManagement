namespace OrderManagement.Business.Interfaces;

public interface IUnitOfWork
{
    IUserRepository Users { get; }

    IProductRepository Products { get; }

    IOrderRepository Orders { get; }

    Task<int> SaveChangesAsync();

    Task ExecuteInTransactionAsync(Func<Task> operation);

    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation);
}