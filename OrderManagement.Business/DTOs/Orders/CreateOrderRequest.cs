using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Business.DTOs.Orders;

public class CreateOrderRequest
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one product is required.")]
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}