namespace OnlineStore.Domain.Services;

// Subscriber A: надсилає покупцеві повідомлення про оплату.
public class NotificationService
{
    private readonly Action<string> _send;

    public NotificationService(Action<string> send)
    {
        _send = send ?? throw new ArgumentNullException(nameof(send));
    }

    // Сигнатура відповідає EventHandler<OrderPaidEventArgs>, тому метод можна підписати через +=.
    public void Handle(object? sender, OrderPaidEventArgs e)
    {
        _send($"Лист для {e.Order.Customer.Email}: дякуємо, {e.Order.Customer.Name}! " +
              $"Замовлення оплачено на суму {e.Order.AmountPaid:F2} грн.");
    }
}
