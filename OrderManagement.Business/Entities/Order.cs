
using OrderManagement.Business.Enums;

namespace OrderManagement.Business.Entities;

public class Order
{
    public int Id { get; set; }

    // Foreign key
    public int UserId { get; set; }

    // Order creation date in UTC
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal TotalAmount { get; set; }

    // Navigation property
    public User User { get; set; } = null!;

    // One order can contain multiple items
    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();
}
