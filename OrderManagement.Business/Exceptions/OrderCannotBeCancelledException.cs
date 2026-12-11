namespace OrderManagement.Business.Exceptions;

public class OrderCannotBeCancelledException : Exception
{
    public OrderCannotBeCancelledException(string message)
        : base(message)
    {
    }
}