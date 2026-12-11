
using OrderManagement.Business.Enums;

namespace OrderManagement.Business.Entities;

public class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    // Navigation property
    public ICollection<Order> Orders { get; set; }
        = new List<Order>();
}
