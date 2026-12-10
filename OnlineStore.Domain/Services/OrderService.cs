namespace OnlineStore.Domain.Services;

// Publisher: визначає, КОЛИ виникає подія OrderPaid. Що робити у відповідь - вирішують subscribers.
public class OrderService
{
    private readonly Action<string> _logger;

    // Стандартний .NET event pattern: EventHandler<TEventArgs>?
    public event EventHandler<OrderPaidEventArgs>? OrderPaid;

    public OrderService(Action<string> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // Action<string> logger застосовано у трьох domain operations: AddItem, Pay, Cancel.
    public void AddItem(Order order, Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(order);
        order.AddItem(product, quantity);
        _logger($"Додано {product.Name} x{quantity} до замовлення {ShortId(order)}");
    }

    public void Pay(Order order, IPaymentMethod paymentMethod, Func<decimal, decimal>? discountPolicy = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(paymentMethod);

        // Якщо оплата неуспішна, order.Pay кине виняток і виконання до події не дійде:
        // OrderPaid виникає лише після успішної оплати і зміни стану замовлення.
        var receipt = order.Pay(paymentMethod, discountPolicy);
        _logger($"Оплачено замовлення {ShortId(order)}: {order.AmountPaid:F2} грн");

        OnOrderPaid(new OrderPaidEventArgs(order, receipt));
    }

    public void Cancel(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        order.Cancel();
        _logger($"Скасовано замовлення {ShortId(order)}");
    }

    // Подію викликають лише через цей метод. ?. не викличе нічого, якщо підписників немає.
    protected virtual void OnOrderPaid(OrderPaidEventArgs e) => OrderPaid?.Invoke(this, e);

    private static string ShortId(Order order) => order.Id.ToString()[..8];
}
