
using OrderManagement.Business.Entities;

namespace OrderManagement.Business.Interfaces;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
}
