using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OnlineStore.Domain;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Notifications;

Console.WriteLine("Modern Programming Course");
Console.WriteLine();
Console.WriteLine("Student: Кухар Анастасія Романівна ");
Console.WriteLine("Group: 401TK");
Console.WriteLine();
Console.WriteLine("Variant: 13(1)");
Console.WriteLine("Domain: Online Store");
Console.WriteLine();
Console.WriteLine(".NET: 10");
Console.WriteLine();

Console.WriteLine("Lab 10: SOLID, Dependency Injection and Logging");
Console.WriteLine();

// Тестові дані з попередніх лабораторних
var customers = TestData.CreateCustomers().GetAll().ToList();
var products = TestData.CreateProducts().GetAll().ToList();
var laptop = products.First(p => p.Name == "Ноутбук");
var mouse = products.First(p => p.Name == "Мишка");
IPaymentMethod card = new CardPayment("4111 1111 1111 1111");

// ---------- Composition root: єдине місце, де збирається граф об'єктів ----------
// Сценарій 1: повідомлення виводяться в консоль
using var consoleHost = CreateHost(services =>
    services.AddSingleton<INotificationService, ConsoleNotificationService>());
RunScenario("Сценарій 1: ConsoleNotificationService", consoleHost);

Console.WriteLine();

// Сценарій 2: ТОЙ САМИЙ OrderApplicationService, але інша реалізація INotificationService.
// Код сервісу не змінювався: змінилась лише одна реєстрація.
var inMemoryNotifications = new InMemoryNotificationService();
using var inMemoryHost = CreateHost(services =>
    services.AddSingleton<INotificationService>(inMemoryNotifications));
RunScenario("Сценарій 2: InMemoryNotificationService", inMemoryHost);

Console.WriteLine();
Console.WriteLine($"InMemory: надіслано повідомлень: {inMemoryNotifications.Sent.Count}");
foreach (var notification in inMemoryNotifications.Sent)
    Console.WriteLine($"  кому: {notification.Recipient} | {notification.Message}");

// Створює host: контейнер сервісів (IServiceCollection) -> IServiceProvider
IHost CreateHost(Action<IServiceCollection> registerNotifications)
{
    var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory   // appsettings.json береться з каталогу застосунку
    });

    registerNotifications(builder.Services);                    // яка саме реалізація INotificationService
    builder.Services.AddTransient<OrderApplicationService>();   // залежності підставить контейнер

    return builder.Build();
}

void RunScenario(string title, IHost host)
{
    Console.WriteLine($"=== {title} ===");

    // GetRequiredService викликається лише тут, у composition root.
    // Domain-класи не знають про контейнер (немає Service Locator).
    var service = host.Services.GetRequiredService<OrderApplicationService>();

    Console.WriteLine("--- Успішний сценарій: оплата замовлення ---");
    var order = new Order(customers[0]);
    order.AddItem(laptop, 1);
    var receipt = service.PayOrder(order, card);
    Console.WriteLine($"Статус: {order.Status}, квитанція: {receipt}");

    Console.WriteLine("--- Помилковий сценарій: оплата скасованого замовлення ---");
    var cancelled = new Order(customers[1]);
    cancelled.AddItem(mouse, 1);
    cancelled.Cancel();
    try
    {
        service.PayOrder(cancelled, card);
    }
    catch (InvalidOperationException ex)
    {
        // Попередня поведінка з винятками збережена: правило перевіряє Order.Pay
        Console.WriteLine($"Виняток: {ex.Message}");
    }
    Console.WriteLine($"Статус: {cancelled.Status}");
}
