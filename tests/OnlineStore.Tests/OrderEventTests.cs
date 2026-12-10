using OnlineStore.Domain;
using OnlineStore.Domain.Services;
using OnlineStore.Tests.Fakes;

namespace OnlineStore.Tests;

public class OrderEventTests
{
    // Логер самого OrderService у цих тестах не потрібен, тому передаємо порожню дію
    private static OrderService CreateService() => new(_ => { });

    [Fact]
    public void Pay_WhenSuccessful_RaisesOrderPaidOnce()
    {
        // Arrange: підписуємо тестовий обробник, який збирає отримані дані події
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        var raised = new List<OrderPaidEventArgs>();
        service.OrderPaid += (_, e) => raised.Add(e);

        // Act
        service.Pay(order, new FakePaymentMethod());

        // Assert: подія виникла рівно один раз і містить правильні дані
        var args = Assert.Single(raised);
        Assert.Same(order, args.Order);
        Assert.Equal("fake-receipt-1", args.Receipt);
    }

    [Fact]
    public void Pay_WhenAlreadyPaid_DoesNotRaiseOrderPaidAgain()
    {
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        var payment = new FakePaymentMethod();
        var eventCount = 0;
        service.OrderPaid += (_, _) => eventCount++;
        service.Pay(order, payment);   // успішна оплата: подія №1

        Assert.Throws<InvalidOperationException>(() => service.Pay(order, payment));

        Assert.Equal(1, eventCount);
    }

    [Fact]
    public void Pay_WhenAmountIsBelowMinimum_DoesNotRaiseOrderPaid()
    {
        var service = CreateService();
        var order = new Order(TestObjects.CreateCustomer());
        order.AddItem(new Product("Sticker", 10m), 1);
        var eventCount = 0;
        service.OrderPaid += (_, _) => eventCount++;

        Assert.Throws<DomainRuleViolationException>(() => service.Pay(order, new FakePaymentMethod()));

        Assert.Equal(0, eventCount);
    }

    [Fact]
    public void Pay_WhenPaymentMethodFails_DoesNotRaiseOrderPaid()
    {
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        var payment = new FakePaymentMethod { ExceptionToThrow = new InvalidOperationException("gateway unavailable") };
        var eventCount = 0;
        service.OrderPaid += (_, _) => eventCount++;

        Assert.Throws<InvalidOperationException>(() => service.Pay(order, payment));

        Assert.Equal(0, eventCount);
    }

    [Fact]
    public void Pay_WhenOrderIsCancelled_DoesNotRaiseOrderPaid()
    {
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        service.Cancel(order);
        var eventCount = 0;
        service.OrderPaid += (_, _) => eventCount++;

        Assert.Throws<InvalidOperationException>(() => service.Pay(order, new FakePaymentMethod()));

        Assert.Equal(0, eventCount);
    }

    // Додаткове завдання: два підписники на одну подію, повідомлення збираються у fake-списки
    [Fact]
    public void Pay_NotifiesBothSubscribers()
    {
        // Arrange
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        var notifications = new List<string>();
        var logs = new List<string>();
        var notificationService = new NotificationService(notifications.Add);
        var loggingService = new LoggingService(logs.Add);
        service.OrderPaid += notificationService.Handle;
        service.OrderPaid += loggingService.Handle;

        // Act
        service.Pay(order, new FakePaymentMethod());

        // Assert: кожен підписник отримав подію рівно один раз
        var notification = Assert.Single(notifications);
        Assert.Contains(order.Customer.Email, notification);
        Assert.Contains($"{order.AmountPaid:F2}", notification);

        var logLine = Assert.Single(logs);
        Assert.Contains("OrderPaid", logLine);
        Assert.Contains("fake-receipt-1", logLine);
    }

    [Fact]
    public void Pay_AfterUnsubscribe_DoesNotNotifyRemovedSubscriber()
    {
        var service = CreateService();
        var order = TestObjects.CreatePayableOrder();
        var notifications = new List<string>();
        var logs = new List<string>();
        var notificationService = new NotificationService(notifications.Add);
        var loggingService = new LoggingService(logs.Add);
        service.OrderPaid += notificationService.Handle;
        service.OrderPaid += loggingService.Handle;
        service.OrderPaid -= loggingService.Handle;   // відписуємо одного

        service.Pay(order, new FakePaymentMethod());

        Assert.Single(notifications);
        Assert.Empty(logs);
    }
}
