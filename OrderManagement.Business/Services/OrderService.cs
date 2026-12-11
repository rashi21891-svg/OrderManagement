using OrderManagement.Business.DTOs.Orders;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Enums;
using OrderManagement.Business.Exceptions;
using OrderManagement.Business.Interfaces;

namespace OrderManagement.Business.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;

    public OrderService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<OrderResponse> PlaceOrderAsync(
        int userId,
        CreateOrderRequest request)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid customer.");

        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("At least one product is required.");

        if (request.Items.Any(x => x.ProductId <= 0 || x.Quantity <= 0))
            throw new ArgumentException("Product ID and quantity must be positive.");

        // Combine duplicate product IDs into a single order line.
        var requestedItems = request.Items
            .GroupBy(x => x.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var productIds = requestedItems
                .Select(x => x.ProductId)
                .ToList();

            var products = await _unitOfWork.Products.FindAsync(
                x => productIds.Contains(x.Id));

            var productDictionary = products.ToDictionary(x => x.Id);

            // Verify that every requested product exists.
            foreach (var item in requestedItems)
            {
                if (!productDictionary.ContainsKey(item.ProductId))
                {
                    throw new ProductNotFoundException(
                        $"Product with ID {item.ProductId} was not found.");
                }
            }

            var order = new Order
            {
                UserId = userId,
                CreatedDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                TotalAmount = 0
            };

            foreach (var item in requestedItems)
            {
                var product = productDictionary[item.ProductId];

                // Atomic stock check and decrease.
                var stockUpdated = await _unitOfWork.Products
                    .TryDecreaseStockAsync(
                        item.ProductId,
                        item.Quantity);

                if (!stockUpdated)
                {
                    throw new InsufficientStockException(
                        $"Insufficient stock for product: {product.Name}.");
                }

                // Capture the current database price at purchase time.
                var unitPrice = product.Price;

                var subtotal = unitPrice * item.Quantity;

                order.TotalAmount += subtotal;

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice
                });
            }

            await _unitOfWork.Orders.AddAsync(order);

            await _unitOfWork.SaveChangesAsync();

            return new OrderResponse
            {
                Id = order.Id,
                UserId = order.UserId,
                CreatedDate = order.CreatedDate,
                Status = order.Status,
                TotalAmount = order.TotalAmount,

                Items = order.OrderItems.Select(x => new OrderItemResponse
                {
                    ProductId = x.ProductId,
                    ProductName = productDictionary[x.ProductId].Name,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice,
                    Subtotal = x.Quantity * x.UnitPrice
                }).ToList()
            };
        });
    }
    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        var order = await _unitOfWork.Orders
            .GetOrderWithItemsAsync(orderId);

        if (order == null)
            return null;

        return new OrderResponse
        {
            Id = order.Id,
            UserId = order.UserId,
            CreatedDate = order.CreatedDate,
            Status = order.Status,
            TotalAmount = order.TotalAmount,

            Items = order.OrderItems.Select(x => new OrderItemResponse
            {
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice,
                Subtotal = x.Quantity * x.UnitPrice
            }).ToList()
        };
    }

    public async Task<OrderListResponse> GetMyOrdersAsync(
    int userId,
    int page,
    int pageSize)
    {
        if (page < 1)
            throw new ArgumentException("Page must be greater than zero.");

        if (pageSize < 1 || pageSize > 100)
            throw new ArgumentException(
                "Page size must be between 1 and 100.");

        var orders = await _unitOfWork.Orders
            .GetOrdersByUserIdAsync(userId, page, pageSize);

        var totalRecords = await _unitOfWork.Orders
            .GetOrderCountByUserIdAsync(userId);

        return new OrderListResponse
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize),

            Orders = orders.Select(order => new OrderResponse
            {
                Id = order.Id,
                UserId = order.UserId,
                CreatedDate = order.CreatedDate,
                Status = order.Status,
                TotalAmount = order.TotalAmount,

                Items = new List<OrderItemResponse>()
            }).ToList()
        };
    }
    public async Task CancelOrderAsync(
     int orderId,
     int userId,
     bool isAdmin)
    {
        if (orderId <= 0)
            throw new ArgumentException("Invalid order ID.");

        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // 1. Get order with its items
            var order = await _unitOfWork.Orders
                .GetOrderWithItemsAsync(orderId);

            // 2. Check order exists
            if (order == null)
                throw new KeyNotFoundException("Order not found.");

            // 3. Check ownership
            if (!isAdmin && order.UserId != userId)
            {
                throw new UnauthorizedAccessException(
                    "You are not allowed to cancel this order.");
            }

            // 4. Atomically change status
            var cancelled = await _unitOfWork.Orders
                .TryMarkAsCancelledAsync(orderId);

            if (!cancelled)
            {
                throw new OrderCannotBeCancelledException(
                    "Order is already cancelled or its current status does not allow cancellation.");
            }

            // 5. Restore product stock
            foreach (var item in order.OrderItems)
            {
                await _unitOfWork.Products.RestoreStockAsync(
                    item.ProductId,
                    item.Quantity);
            }
        });
    }
    public async Task UpdateOrderStatusAsync(
    int orderId,
    OrderStatus newStatus)
    {
        if (orderId <= 0)
            throw new ArgumentException("Invalid order ID.");

        // Get existing order
        var order = await _unitOfWork.Orders.GetByIdAsync(orderId);

        if (order == null)
            throw new KeyNotFoundException("Order not found.");

        // Determine the only allowed next status
        OrderStatus expectedNextStatus = order.Status switch
        {
            OrderStatus.Pending => OrderStatus.Confirmed,

            OrderStatus.Confirmed => OrderStatus.Shipped,

            OrderStatus.Shipped => OrderStatus.Delivered,

            _ => throw new OrderStatusTransitionException(
                $"Order cannot be updated from {order.Status} status.")
        };

        // Validate requested transition
        if (newStatus != expectedNextStatus)
        {
            throw new OrderStatusTransitionException(
                $"Invalid status transition. Current status is {order.Status}. " +
                $"Only {expectedNextStatus} is allowed.");
        }

        // Update status conditionally in database
        var updated = await _unitOfWork.Orders.TryUpdateStatusAsync(
            orderId,
            order.Status,
            newStatus);

        if (!updated)
        {
            throw new OrderStatusTransitionException(
                "Order status was changed by another request. Please refresh and try again.");
        }
    }
}