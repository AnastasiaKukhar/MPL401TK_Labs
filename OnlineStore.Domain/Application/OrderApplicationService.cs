using OnlineStore.Domain.Notifications;

namespace OnlineStore.Domain.Application;

// Прикладний сервіс: координує одну операцію (оплата замовлення) і нічого не вирішує сам.
//
// SRP: клас відповідає лише за послідовність кроків "оплатити -> повідомити".
//      Правила предметної області (які статуси дозволені, мінімальна сума, знижка)
//      залишаються в Order.Pay, а спосіб надсилання повідомлення - в INotificationService.
// DIP: залежність від INotificationService надходить через конструктор.
//      Сервіс не створює її через new і не звертається до контейнера (Service Locator).
public sealed class OrderApplicationService
{
    private readonly INotificationService _notifications;

    public OrderApplicationService(INotificationService notifications)
    {
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
    }

    public string PayOrder(Order order, IPaymentMethod paymentMethod, Func<decimal, decimal>? discountPolicy = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(paymentMethod);

        // Усі предметні правила перевіряє Order.Pay. Якщо оплата заборонена, він кине виняток,
        // а виконання не дійде до надсилання повідомлення (виняток не перехоплюємо і не приховуємо).
        var receipt = order.Pay(paymentMethod, discountPolicy);

        _notifications.Send(
            order.Customer.Email,
            $"Замовлення {order.Id.ToString()[..8]} оплачено: {order.AmountPaid:F2} грн.");

        return receipt;
    }
}
