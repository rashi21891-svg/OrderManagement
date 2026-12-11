using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Enums;
using OrderManagement.DataAccess.Context;

namespace OrderManagement.DataAccess.Seed;

public class DatabaseSeeder
{
    private readonly OrderDbContext _context;
    private readonly IConfiguration _configuration;

    public DatabaseSeeder(
        OrderDbContext context,
        IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task SeedAsync()
    {
        await _context.Database.MigrateAsync();

        var adminEmail = _configuration["SeedUsers:AdminEmail"];
        var adminPassword = _configuration["SeedUsers:AdminPassword"];
        var customerEmail = _configuration["SeedUsers:CustomerEmail"];
        var customerPassword = _configuration["SeedUsers:CustomerPassword"];

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword) ||
            string.IsNullOrWhiteSpace(customerEmail) ||
            string.IsNullOrWhiteSpace(customerPassword))
        {
            throw new InvalidOperationException(
                "Seed user credentials are missing from configuration.");
        }

        if (!await _context.Users.AnyAsync(x => x.Email == adminEmail))
        {
            var admin = new User
            {
                Email = adminEmail.Trim().ToLowerInvariant(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = UserRole.Admin
            };

            await _context.Users.AddAsync(admin);
        }

        if (!await _context.Users.AnyAsync(x => x.Email == customerEmail))
        {
            var customer = new User
            {
                Email = customerEmail.Trim().ToLowerInvariant(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(customerPassword),
                Role = UserRole.Customer
            };

            await _context.Users.AddAsync(customer);
        }

        await _context.SaveChangesAsync();
    }
}