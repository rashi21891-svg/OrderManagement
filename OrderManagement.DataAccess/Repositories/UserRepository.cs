
using Microsoft.EntityFrameworkCore;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Interfaces;
using OrderManagement.DataAccess.Context;

namespace OrderManagement.DataAccess.Repositories;

public class UserRepository
    : GenericRepository<User>, IUserRepository
{
    public UserRepository(OrderDbContext context)
        : base(context)
    {
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Email == email);
    }
}
