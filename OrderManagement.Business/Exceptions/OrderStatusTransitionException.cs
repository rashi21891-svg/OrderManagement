namespace OrderManagement.Business.Exceptions;

public class OrderStatusTransitionException : Exception
{
    public OrderStatusTransitionException(string message)
        : base(message)
    {
    }
}