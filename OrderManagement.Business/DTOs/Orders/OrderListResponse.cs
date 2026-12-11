namespace OrderManagement.Business.DTOs.Orders;

public class OrderListResponse
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalRecords { get; set; }
    public int TotalPages { get; set; }

    public List<OrderResponse> Orders { get; set; } = new();
}