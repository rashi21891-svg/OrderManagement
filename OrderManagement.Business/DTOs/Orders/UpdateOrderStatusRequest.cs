using System.ComponentModel.DataAnnotations;
using OrderManagement.Business.Enums;

namespace OrderManagement.Business.DTOs.Orders;

public class UpdateOrderStatusRequest
{
    [Required]
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus Status { get; set; }
}