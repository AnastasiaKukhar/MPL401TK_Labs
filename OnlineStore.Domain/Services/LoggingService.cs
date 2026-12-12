namespace OnlineStore.Domain.Services;

// Subscriber B: записує подію в журнал.
public class LoggingService
{
    private readonly Action<string> _logger;

    public LoggingService(Action<string> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Handle(object? sender, OrderPaidEventArgs e)
    {
        _logger($"[LOG] OrderPaid: {e.Order.Id.ToString()[..8]}, покупець {e.Order.Customer.Name}, " +
                $"квитанція: {e.Receipt}");
    }
}
