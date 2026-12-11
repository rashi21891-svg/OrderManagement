using OrderManagement.Business.DTOs.Orders;
using OrderManagement.Business.Enums;

namespace OrderManagement.Business.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> PlaceOrderAsync(
        int userId,
        CreateOrderRequest request);

    Task<OrderResponse?> GetOrderByIdAsync(int orderId);

    Task<OrderListResponse> GetMyOrdersAsync(
        int userId,
        int page,
        int pageSize);

    Task CancelOrderAsync(int orderId, int userId, bool isAdmin);
    Task UpdateOrderStatusAsync(
    int orderId,
    OrderStatus newStatus);
}