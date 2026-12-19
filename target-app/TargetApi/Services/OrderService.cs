namespace TargetApi.Services;

public interface IOrderService
{
    decimal CalculateDiscount(decimal amount, int divisor);
}

public class OrderService : IOrderService
{
    public decimal CalculateDiscount(decimal amount, int divisor)
    {
        // Intentional DivideByZeroException when divisor is 0
        return amount / divisor;
    }
}
