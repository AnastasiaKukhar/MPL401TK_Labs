using OnlineStore.Domain;
using OnlineStore.Domain.Services;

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

// Action<string>: logger з міткою часу
Action<string> logger = message =>
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");

Console.WriteLine("Lab 5: Delegates, Lambda Expressions, Events, Extension Methods");
Console.WriteLine();

// ----- Func<decimal, decimal>: політики знижок -----
Console.WriteLine("Політики знижок для суми 10000 грн:");
Console.WriteLine($"  NoDiscount:            {DiscountPolicies.NoDiscount(10000m):F2}");
Console.WriteLine($"  TenPercentDiscount:    {DiscountPolicies.TenPercentDiscount(10000m):F2}");
Console.WriteLine($"  TwentyPercentDiscount: {DiscountPolicies.TwentyPercentDiscount(10000m):F2}");
Console.WriteLine();

// ----- Тестові дані з lab 4 -----
var customers = TestData.CreateCustomers().GetAll().ToList();
var products = TestData.CreateProducts().GetAll().ToList();
var laptop = products.First(p => p.Name == "Ноутбук");
var mouse = products.First(p => p.Name == "Мишка");
var headphones = products.First(p => p.Name == "Навушники");

// ----- Event: publisher і два subscribers -----
var orderService = new OrderService(logger);
var notificationService = new NotificationService(message => Console.WriteLine($"  [EMAIL] {message}"));
var loggingService = new LoggingService(logger);

orderService.OrderPaid += notificationService.Handle;
orderService.OrderPaid += loggingService.Handle;

IPaymentMethod card = new CardPayment("4111 1111 1111 1111");
IPaymentMethod transfer = new BankTransferPayment("UA213223130000026007233566001");

Console.WriteLine("--- Створення і оплата замовлень (подію обробляють 2 subscribers) ---");

var bigOrder = new Order(customers[0]);
orderService.AddItem(bigOrder, laptop, 1);
orderService.AddItem(bigOrder, mouse, 2);

var smallOrder = new Order(customers[1]);
orderService.AddItem(smallOrder, mouse, 1);

var mediumOrder = new Order(customers[2]);
orderService.AddItem(mediumOrder, headphones, 2);

var orders = new List<Order> { bigOrder, smallOrder, mediumOrder };

orderService.Pay(bigOrder, card, DiscountPolicies.TwentyPercentDiscount);
Console.WriteLine();
orderService.Pay(smallOrder, transfer, DiscountPolicies.NoDiscount);
Console.WriteLine();

// -= : відписуємо LoggingService, тепер подію обробляє лише NotificationService
Console.WriteLine("--- Після -= (LoggingService відписано) ---");
orderService.OrderPaid -= loggingService.Handle;
orderService.Pay(mediumOrder, card, DiscountPolicies.TenPercentDiscount);
Console.WriteLine();

var cancelled = new Order(customers[3]);
orderService.AddItem(cancelled, mouse, 1);
orderService.Cancel(cancelled);
Console.WriteLine();

// ----- Predicate<Order> -----
Console.WriteLine("--- Predicate<Order>: Total >= 5000 ---");
foreach (var order in orders.FindAll(OrderRules.IsLarge))
    Console.WriteLine($"  Велике замовлення: {order.Customer.Name}, {order.Total:F2} грн");
Console.WriteLine();

// ----- Extension methods -----
Console.WriteLine("--- Extension methods ---");
foreach (var order in orders)
{
    Console.WriteLine(order.GetSummary());
    Console.WriteLine($"  IsLargeOrder: {order.IsLargeOrder()}, TotalQuantity: {order.TotalQuantity}, " +
                      $"сплачено: {order.AmountPaid:F2} грн");
}
