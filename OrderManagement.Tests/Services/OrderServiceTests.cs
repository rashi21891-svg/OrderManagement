using Moq;
using Xunit;

using OrderManagement.Business.Entities;
using OrderManagement.Business.Enums;
using OrderManagement.Business.Exceptions;
using OrderManagement.Business.Interfaces;
using OrderManagement.Business.Services;
using OrderManagement.Business.DTOs.Orders;

namespace OrderManagement.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;

    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _productRepositoryMock = new Mock<IProductRepository>();

        _orderRepositoryMock = new Mock<IOrderRepository>();

        _unitOfWorkMock
            .Setup(x => x.Products)
            .Returns(_productRepositoryMock.Object);

        _unitOfWorkMock
            .Setup(x => x.Orders)
            .Returns(_orderRepositoryMock.Object);

        // Execute the transaction operation in our unit tests.
        _unitOfWorkMock
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<Task<OrderResponse>>>()))
            .Returns((Func<Task<OrderResponse>> operation) => operation());

        _unitOfWorkMock
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<Task>>()))
            .Returns((Func<Task> operation) => operation());

        _orderService = new OrderService(_unitOfWorkMock.Object);
    }

    // -------------------------------------------------------
    // TEST 1: Successful order placement
    // -------------------------------------------------------

    [Fact]
    public async Task PlaceOrderAsync_WithAvailableStock_ShouldCreateOrder()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Laptop",
            Price = 50000,
            StockQuantity = 10
        };

        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    Quantity = 2
                }
            }
        };

        _productRepositoryMock
            .Setup(x => x.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .ReturnsAsync(new List<Product> { product });

        _productRepositoryMock
            .Setup(x => x.TryDecreaseStockAsync(1, 2))
            .ReturnsAsync(true);

        _orderRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Order>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync())
            .ReturnsAsync(1);

        // Act
        var result = await _orderService.PlaceOrderAsync(10, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.UserId);
        Assert.Equal(OrderStatus.Pending, result.Status);
        Assert.Equal(100000, result.TotalAmount);
        Assert.Single(result.Items);

        Assert.Equal(1, result.Items[0].ProductId);
        Assert.Equal("Laptop", result.Items[0].ProductName);
        Assert.Equal(2, result.Items[0].Quantity);
        Assert.Equal(50000, result.Items[0].UnitPrice);

        _productRepositoryMock.Verify(
            x => x.TryDecreaseStockAsync(1, 2),
            Times.Once);

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(),
            Times.Once);
    }

    // -------------------------------------------------------
    // TEST 2: Insufficient stock
    // -------------------------------------------------------

    [Fact]
    public async Task PlaceOrderAsync_WithInsufficientStock_ShouldThrowException()
    {
        // Arrange
        var product = new Product
        {
            Id = 1,
            Name = "Laptop",
            Price = 50000,
            StockQuantity = 1
        };

        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    Quantity = 5
                }
            }
        };

        _productRepositoryMock
            .Setup(x => x.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .ReturnsAsync(new List<Product> { product });

        _productRepositoryMock
            .Setup(x => x.TryDecreaseStockAsync(1, 5))
            .ReturnsAsync(false);

        // Act
        var exception = await Assert.ThrowsAsync<InsufficientStockException>(
            () => _orderService.PlaceOrderAsync(10, request));

        // Assert
        Assert.Contains("Laptop", exception.Message);

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Never);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(),
            Times.Never);
    }

    // -------------------------------------------------------
    // TEST 3: Product not found
    // -------------------------------------------------------

    [Fact]
    public async Task PlaceOrderAsync_WithInvalidProduct_ShouldThrowException()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 99,
                    Quantity = 2
                }
            }
        };

        _productRepositoryMock
            .Setup(x => x.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .ReturnsAsync(new List<Product>());

        // Act
        var exception = await Assert.ThrowsAsync<ProductNotFoundException>(
            () => _orderService.PlaceOrderAsync(10, request));

        // Assert
        Assert.Contains("99", exception.Message);

        _productRepositoryMock.Verify(
            x => x.TryDecreaseStockAsync(
                It.IsAny<int>(),
                It.IsAny<int>()),
            Times.Never);

        _orderRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>()),
            Times.Never);
    }

    // -------------------------------------------------------
    // TEST 4: Invalid quantity
    // -------------------------------------------------------

    [Fact]
    public async Task PlaceOrderAsync_WithInvalidQuantity_ShouldThrowException()
    {
        // Arrange
        var request = new CreateOrderRequest
        {
            Items = new List<CreateOrderItemRequest>
            {
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    Quantity = 0
                }
            }
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _orderService.PlaceOrderAsync(10, request));

        _productRepositoryMock.Verify(
            x => x.FindAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()),
            Times.Never);
    }

    // -------------------------------------------------------
    // TEST 5: Successful cancellation and stock restoration
    // -------------------------------------------------------

    [Fact]
    public async Task CancelOrderAsync_WithPendingOrder_ShouldRestoreStock()
    {
        // Arrange
        var order = new Order
        {
            Id = 1,
            UserId = 10,
            Status = OrderStatus.Pending,
            OrderItems = new List<OrderItem>
            {
                new OrderItem
                {
                    ProductId = 1,
                    Quantity = 2,
                    UnitPrice = 50000
                }
            }
        };

        _orderRepositoryMock
            .Setup(x => x.GetOrderWithItemsAsync(1))
            .ReturnsAsync(order);

        _orderRepositoryMock
            .Setup(x => x.TryMarkAsCancelledAsync(1))
            .ReturnsAsync(true);

        _productRepositoryMock
            .Setup(x => x.RestoreStockAsync(1, 2))
            .Returns(Task.CompletedTask);

        // Act
        await _orderService.CancelOrderAsync(
            orderId: 1,
            userId: 10,
            isAdmin: false);

        // Assert
        _orderRepositoryMock.Verify(
            x => x.TryMarkAsCancelledAsync(1),
            Times.Once);

        _productRepositoryMock.Verify(
            x => x.RestoreStockAsync(1, 2),
            Times.Once);
    }

    // -------------------------------------------------------
    // TEST 6: Prevent duplicate stock restoration
    // -------------------------------------------------------

    [Fact]
    public async Task CancelOrderAsync_WhenAlreadyCancelled_ShouldNotRestoreStock()
    {
        // Arrange
        var order = new Order
        {
            Id = 1,
            UserId = 10,
            Status = OrderStatus.Cancelled,
            OrderItems = new List<OrderItem>
            {
                new OrderItem
                {
                    ProductId = 1,
                    Quantity = 2,
                    UnitPrice = 50000
                }
            }
        };

        _orderRepositoryMock
            .Setup(x => x.GetOrderWithItemsAsync(1))
            .ReturnsAsync(order);

        _orderRepositoryMock
            .Setup(x => x.TryMarkAsCancelledAsync(1))
            .ReturnsAsync(false);

        // Act & Assert
        await Assert.ThrowsAsync<OrderCannotBeCancelledException>(
            () => _orderService.CancelOrderAsync(1, 10, false));

        _productRepositoryMock.Verify(
            x => x.RestoreStockAsync(
                It.IsAny<int>(),
                It.IsAny<int>()),
            Times.Never);
    }

    // -------------------------------------------------------
    // TEST 7: Successful status progression
    // -------------------------------------------------------

    [Fact]
    public async Task UpdateOrderStatusAsync_PendingToConfirmed_ShouldSucceed()
    {
        // Arrange
        var order = new Order
        {
            Id = 1,
            UserId = 10,
            Status = OrderStatus.Pending
        };

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        _orderRepositoryMock
            .Setup(x => x.TryUpdateStatusAsync(
                1,
                OrderStatus.Pending,
                OrderStatus.Confirmed))
            .ReturnsAsync(true);

        // Act
        await _orderService.UpdateOrderStatusAsync(
            1,
            OrderStatus.Confirmed);

        // Assert
        _orderRepositoryMock.Verify(
            x => x.TryUpdateStatusAsync(
                1,
                OrderStatus.Pending,
                OrderStatus.Confirmed),
            Times.Once);
    }

    // -------------------------------------------------------
    // TEST 8: Reject invalid status transition
    // -------------------------------------------------------

    [Fact]
    public async Task UpdateOrderStatusAsync_PendingToShipped_ShouldThrowException()
    {
        // Arrange
        var order = new Order
        {
            Id = 1,
            UserId = 10,
            Status = OrderStatus.Pending
        };

        _orderRepositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(order);

        // Act & Assert
        await Assert.ThrowsAsync<OrderStatusTransitionException>(
            () => _orderService.UpdateOrderStatusAsync(
                1,
                OrderStatus.Shipped));

        _orderRepositoryMock.Verify(
            x => x.TryUpdateStatusAsync(
                It.IsAny<int>(),
                It.IsAny<OrderStatus>(),
                It.IsAny<OrderStatus>()),
            Times.Never);
    }
}