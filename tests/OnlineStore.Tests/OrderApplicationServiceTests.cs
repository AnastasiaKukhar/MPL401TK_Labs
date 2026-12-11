using Microsoft.Extensions.Logging;
using OnlineStore.Domain;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Enums;
using OnlineStore.Domain.Notifications;
using OnlineStore.Tests.Fakes;

namespace OnlineStore.Tests;

// Зовнішні залежності сервісу (повідомлення, журнал, оплата) підмінено fake-реалізаціями:
// тести не виводять нічого в консоль і не залежать від контейнера DI.
public class OrderApplicationServiceTests
{
    private static OrderApplicationService CreateService(
        INotificationService notifications,
        ListLogger<OrderApplicationService> logger) => new(notifications, logger);

    [Fact]
    public void PayOrder_WhenSuccessful_SendsNotificationAfterPayment()
    {
        // Arrange
        var notifications = new InMemoryNotificationService();
        var service = CreateService(notifications, new ListLogger<OrderApplicationService>());
        var order = TestObjects.CreatePayableOrder();

        // Act
        var receipt = service.PayOrder(order, new FakePaymentMethod());

        // Assert: оплата відбулась, повідомлення одне і адресоване покупцю
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal("fake-receipt-1", receipt);
        var notification = Assert.Single(notifications.Sent);
        Assert.Equal(order.Customer.Email, notification.Recipient);
        Assert.Contains(order.Id.ToString()[..8], notification.Message);
    }

    [Fact]
    public void PayOrder_WhenSuccessful_LogsTwoInformationMessages()
    {
        var logger = new ListLogger<OrderApplicationService>();
        var service = CreateService(new InMemoryNotificationService(), logger);
        var order = TestObjects.CreatePayableOrder();

        service.PayOrder(order, new FakePaymentMethod());

        Assert.Equal(2, logger.Entries.Count(e => e.Level == LogLevel.Information));
        Assert.DoesNotContain(logger.Entries, e => e.Level >= LogLevel.Warning);
    }

    [Fact]
    public void PayOrder_WhenOrderIsCancelled_ThrowsLogsWarningAndDoesNotNotify()
    {
        // Arrange
        var notifications = new InMemoryNotificationService();
        var logger = new ListLogger<OrderApplicationService>();
        var service = CreateService(notifications, logger);
        var order = TestObjects.CreatePayableOrder();
        order.Cancel();

        // Act + Assert: попередня поведінка з винятком збережена
        Assert.Throws<InvalidOperationException>(() => service.PayOrder(order, new FakePaymentMethod()));

        // Assert: Warning записано, повідомлення не надіслано, стан не змінено
        var warning = Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Contains(order.Id.ToString(), warning.Message);
        Assert.Empty(notifications.Sent);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void PayOrder_WhenAlreadyPaid_DoesNotSendSecondNotification()
    {
        var notifications = new InMemoryNotificationService();
        var service = CreateService(notifications, new ListLogger<OrderApplicationService>());
        var order = TestObjects.CreatePayableOrder();
        var payment = new FakePaymentMethod();
        service.PayOrder(order, payment);

        Assert.Throws<InvalidOperationException>(() => service.PayOrder(order, payment));

        Assert.Single(notifications.Sent);
    }

    [Fact]
    public void PayOrder_WhenAmountIsBelowMinimum_ThrowsDomainRuleViolationLogsWarningAndDoesNotNotify()
    {
        var notifications = new InMemoryNotificationService();
        var logger = new ListLogger<OrderApplicationService>();
        var service = CreateService(notifications, logger);
        var order = new Order(TestObjects.CreateCustomer());
        order.AddItem(new Product("Sticker", 10m), 1);

        Assert.Throws<DomainRuleViolationException>(() => service.PayOrder(order, new FakePaymentMethod()));

        Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Empty(notifications.Sent);
        Assert.Equal(OrderStatus.Created, order.Status);
    }

    [Fact]
    public void PayOrder_WhenNotificationFails_KeepsOrderPaidAndLogsError()
    {
        // Arrange: оплата вдасться, а канал повідомлень недоступний
        var logger = new ListLogger<OrderApplicationService>();
        var service = CreateService(new ThrowingNotificationService(), logger);
        var order = TestObjects.CreatePayableOrder();

        // Act: виняток не виходить назовні, бо гроші вже списано
        var receipt = service.PayOrder(order, new FakePaymentMethod());

        // Assert
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal("fake-receipt-1", receipt);
        var error = Assert.Single(logger.Entries, e => e.Level == LogLevel.Error);
        Assert.NotNull(error.Exception);
    }

    [Fact]
    public void InMemoryNotificationService_StoresMessagesInOrder()
    {
        var notifications = new InMemoryNotificationService();

        notifications.Send("a@example.com", "first");
        notifications.Send("b@example.com", "second");

        Assert.Equal(2, notifications.Sent.Count);
        Assert.Equal(new Notification("a@example.com", "first"), notifications.Sent[0]);
        Assert.Equal(new Notification("b@example.com", "second"), notifications.Sent[1]);
    }
}
