using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Business.DTOs.Orders;
using OrderManagement.Business.Exceptions;
using OrderManagement.Business.Interfaces;

namespace OrderManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    private int GetCurrentUserId()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out var id))
            throw new UnauthorizedAccessException(
                "Invalid user identity.");

        return id;
    }

    // POST: api/orders
    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] CreateOrderRequest request)
    {
        try
        {
            var order = await _orderService.PlaceOrderAsync(
                GetCurrentUserId(),
                request);

            return StatusCode(
                StatusCodes.Status201Created,
                order);
        }
        catch (ProductNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InsufficientStockException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/orders/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Invalid order ID." });

        var order = await _orderService.GetOrderByIdAsync(id);

        if (order == null)
            return NotFound(new { message = "Order not found." });

        var currentUserId = GetCurrentUserId();

        // Admin can view any order.
        // Customer can view only their own order.
        if (!User.IsInRole("Admin") &&
            order.UserId != currentUserId)
        {
            return Forbid();
        }

        return Ok(order);
    }

    // GET: api/orders?page=1&pageSize=10
    [HttpGet]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "Page must be positive and pageSize must be between 1 and 100."
            });
        }

        var result = await _orderService.GetMyOrdersAsync(
            GetCurrentUserId(),
            page,
            pageSize);

        return Ok(result);
    }
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Admin,Customer")]
    public async Task<IActionResult> CancelOrder(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var isAdmin = User.IsInRole("Admin");

            await _orderService.CancelOrderAsync(
                id,
                userId,
                isAdmin);

            return Ok(new
            {
                success = true,
                message = "Order cancelled successfully."
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid();
        }
        catch (OrderCannotBeCancelledException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrderStatus(
    int id,
    [FromBody] UpdateOrderStatusRequest request)
    {
        try
        {
            await _orderService.UpdateOrderStatusAsync(
                id,
                request.Status);

            return Ok(new
            {
                success = true,
                message = "Order status updated successfully.",
                orderId = id,
                status = request.Status.ToString()
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (OrderStatusTransitionException ex)
        {
            return Conflict(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
    }
}