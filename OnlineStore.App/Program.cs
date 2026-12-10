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

Console.WriteLine("Lab 6: Exceptions and validation");
Console.WriteLine();

var customers = TestData.CreateCustomers().GetAll().ToList();
var products = TestData.CreateProducts().GetAll().ToList();
var laptop = products.First(p => p.Name == "Ноутбук");
var mouse = products.First(p => p.Name == "Мишка");

Action<string> logger = message => Console.WriteLine($"  [log] {message}");
var orderService = new OrderService(logger);

// Лічильник події OrderPaid: покаже, чи виникала подія після кожної операції.
var orderPaidCount = 0;
orderService.OrderPaid += (_, _) => orderPaidCount++;

IPaymentMethod card = new CardPayment("4111 1111 1111 1111");

var inputRejected = false;   // true, якщо TryParse відхилив введення ще до виклику domain-коду

// Рядки імітують введення користувача (замість Console.ReadLine, щоб демонстрація була відтворюваною).
void AddItemFromInput(Order order, Product product, string input)
{
    // TryParse не кидає виняток на некоректному тексті, а повертає false
    if (!int.TryParse(input, out var quantity))
    {
        Console.WriteLine($"  Error: \"{input}\" - введіть ціле число.");
        inputRejected = true;
        return;
    }

    orderService.AddItem(order, product, quantity);
}

// Виконує операцію і перехоплює різні типи винятків.
// Порядок catch важливий: ArgumentOutOfRangeException успадковує ArgumentException,
// тому більш специфічний тип має стояти раніше.
void Run(string operation, Action action, Order? order = null)
{
    Console.WriteLine($"Operation: {operation}");

    var statusBefore = order?.Status;
    var itemsBefore = order?.Items.Count;
    var totalBefore = order?.Total;
    var eventsBefore = orderPaidCount;
    var failed = false;
    inputRejected = false;

    try
    {
        action();
        if (inputRejected)
        {
            failed = true;
            Console.WriteLine("  Result: відхилено через TryParse, domain-метод не викликався");
        }
        else
        {
            Console.WriteLine("  Result: OK");
        }
    }
    catch (ArgumentOutOfRangeException ex)
    {
        failed = true;
        Console.WriteLine($"  Error (ArgumentOutOfRangeException): {FirstLine(ex.Message)}");
    }
    catch (ArgumentException ex)
    {
        failed = true;
        Console.WriteLine($"  Error (ArgumentException): {FirstLine(ex.Message)}");
    }
    catch (InvalidOperationException ex)
    {
        failed = true;
        Console.WriteLine($"  Error (InvalidOperationException): {ex.Message}");
    }
    catch (DomainRuleViolationException ex)
    {
        failed = true;
        Console.WriteLine($"  Error (DomainRuleViolationException, rule {ex.RuleName}): {ex.Message}");
    }
    finally
    {
        // finally виконується завжди: і після успіху, і після помилки
        if (order is not null)
        {
            Console.WriteLine($"  Order status: {order.Status}");
            Console.WriteLine($"  Order items count: {order.Items.Count}");
        }

        Console.WriteLine($"  OrderPaid events so far: {orderPaidCount}");
    }

    if (failed)
    {
        var orderUnchanged = order is null ||
            (order.Status == statusBefore && order.Items.Count == itemsBefore && order.Total == totalBefore);
        Console.WriteLine($"  State unchanged: {orderUnchanged}, event not raised: {orderPaidCount == eventsBefore}");
    }

    Console.WriteLine();
}

static string FirstLine(string text) => text.Split('\n')[0];

// ---------- 1. Коректна операція ----------
var order = new Order(customers[0]);
Run("AddItem(Ноутбук, quantity = 1)", () => AddItemFromInput(order, laptop, "1"), order);

// ---------- 2. Некоректні вхідні дані ----------
Run("AddItem(Мишка, quantity = -2)", () => AddItemFromInput(order, mouse, "-2"), order);
Run("AddItem(Мишка, quantity = \"abc\")", () => AddItemFromInput(order, mouse, "abc"), order);
Run("new Product(name = \"\", price = 100)", () => _ = new Product("", 100m));
Run("new Product(\"Чохол\", price = 0)", () => _ = new Product("Чохол", 0m));

// ---------- 3. Допустимість операцій залежно від стану ----------
Run("Pay(order)", () => orderService.Pay(order, card), order);
Run("Pay(order) вдруге", () => orderService.Pay(order, card), order);
Run("AddItem(Мишка, quantity = 1) в оплачене замовлення", () => AddItemFromInput(order, mouse, "1"), order);

var cancelled = new Order(customers[1]);
orderService.AddItem(cancelled, mouse, 1);
orderService.Cancel(cancelled);
Run("Pay(cancelled order)", () => orderService.Pay(cancelled, card), cancelled);
Run("Cancel(cancelled order) вдруге", () => orderService.Cancel(cancelled), cancelled);

// ---------- 4. Власний виняток: бізнес-правило ----------
var cheap = new Order(customers[2]);
orderService.AddItem(cheap, new Product("Наліпка", 10m), 1);
Run("Pay(order на 10 грн)", () => orderService.Pay(cheap, card), cheap);
