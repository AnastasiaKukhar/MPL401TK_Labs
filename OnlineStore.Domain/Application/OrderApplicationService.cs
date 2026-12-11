using Microsoft.Extensions.Logging;
using OnlineStore.Domain.Notifications;

namespace OnlineStore.Domain.Application;

// Прикладний сервіс: координує одну операцію (оплата замовлення) і нічого не вирішує сам.
//
// SRP: клас відповідає лише за послідовність кроків "оплатити -> повідомити -> записати в журнал".
//      Правила предметної області (які статуси дозволені, мінімальна сума, знижка)
//      залишаються в Order.Pay, а спосіб надсилання повідомлення - в INotificationService.
// DIP: обидві залежності (INotificationService, ILogger<T>) надходять через конструктор.
//      Сервіс не створює їх через new і не звертається до контейнера (Service Locator).
public sealed class OrderApplicationService
{
    private readonly INotificationService _notifications;
    private readonly ILogger<OrderApplicationService> _logger;

    public OrderApplicationService(
        INotificationService notifications,
        ILogger<OrderApplicationService> logger)
    {
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string PayOrder(Order order, IPaymentMethod paymentMethod, Func<decimal, decimal>? discountPolicy = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(paymentMethod);

        // Message template: {OrderId} - іменований параметр, а не інтерполяція рядка.
        // Так значення зберігаються як структуровані дані і їх можна фільтрувати.
        _logger.LogInformation("Paying order {OrderId} for customer {CustomerName}", order.Id, order.Customer.Name);

        string receipt;
        try
        {
            // Усі предметні правила перевіряє Order.Pay.
            receipt = order.Pay(paymentMethod, discountPolicy);
        }
        catch (InvalidOperationException ex)
        {
            // Очікувана відмова (скасоване, вже оплачене, порожнє замовлення): Warning.
            // Виняток передаємо далі без змін, тобто попередня поведінка збережена.
            _logger.LogWarning("Payment of order {OrderId} rejected in status {Status}: {Reason}", order.Id, order.Status, ex.Message);
            throw;
        }
        catch (DomainRuleViolationException ex)
        {
            _logger.LogWarning("Payment of order {OrderId} violates rule {RuleName}: {Reason}", order.Id, ex.RuleName, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            // Непередбачена помилка: Error разом із винятком
            _logger.LogError(ex, "Unexpected error while paying order {OrderId}", order.Id);
            throw;
        }

        _logger.LogInformation("Order {OrderId} paid, amount {AmountPaid}", order.Id, order.AmountPaid);

        NotifyCustomer(order);
        return receipt;
    }

    // Повідомлення надсилається лише після успішної оплати (сюди виконання не доходить, якщо Pay кинув виняток).
    // Оплата вже відбулась, тому збій повідомлення не скасовує її: записуємо Error і не перекидаємо виняток.
    private void NotifyCustomer(Order order)
    {
        try
        {
            _notifications.Send(
                order.Customer.Email,
                $"Замовлення {order.Id.ToString()[..8]} оплачено: {order.AmountPaid:F2} грн.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Order {OrderId} was paid, but the notification failed", order.Id);
        }
    }
}
