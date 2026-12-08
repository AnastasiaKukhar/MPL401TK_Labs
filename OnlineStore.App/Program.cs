using OnlineStore.Domain;
using OnlineStore.Domain.Enums;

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

// ----- Тестові дані та generic-репозиторії -----
var customerRepository = TestData.CreateCustomers();
var productRepository = TestData.CreateProducts();
var orderRepository = TestData.CreateOrders(customerRepository.GetAll(), productRepository.GetAll());

Console.WriteLine("Lab 4: Collections, Generics, LINQ");
Console.WriteLine($"Customers: {customerRepository.GetAll().Count}, " +
                  $"products: {productRepository.GetAll().Count}, " +
                  $"orders: {orderRepository.GetAll().Count}");

// Демонстрація Add / Remove / GetAll
var temporaryOrder = new Order(customerRepository.GetAll().First());
temporaryOrder.AddItem(productRepository.GetAll().First(), 1);
orderRepository.Add(temporaryOrder);
Console.WriteLine($"Після Add: {orderRepository.GetAll().Count} orders");
var removed = orderRepository.Remove(temporaryOrder);
Console.WriteLine($"Remove -> {removed}, після Remove: {orderRepository.GetAll().Count} orders");
Console.WriteLine();

// Продажі = лише оплачені замовлення (Created і Cancelled у статистику не входять)
var sales = orderRepository.GetAll()
    .Where(o => o.Status == OrderStatus.Paid)
    .ToList();
Console.WriteLine($"Оплачених orders (за ними рахуємо статистику): {sales.Count}");
Console.WriteLine();

var customerNames = customerRepository.GetAll().ToDictionary(c => c.Id, c => c.Name);

// 1
var expensive = OrderStatistics.OrdersAbove(sales, 1000m).ToList();
Console.WriteLine($"1. Orders з Total > 1000: {expensive.Count}");
foreach (var o in expensive)
    Console.WriteLine($"   {Describe(o)}");
Console.WriteLine();

// 2
Console.WriteLine("2. Топ-5 найдорожчих orders:");
foreach (var o in OrderStatistics.TopExpensiveOrders(sales, 5))
    Console.WriteLine($"   {Describe(o)}");
Console.WriteLine();

// 3
Console.WriteLine($"3. Загальна сума продажів: {OrderStatistics.TotalSales(sales):F2} грн");
Console.WriteLine();

// 4
Console.WriteLine($"4. Середня вартість order: {OrderStatistics.AverageOrderValue(sales):F2} грн");
Console.WriteLine();

// 5
Console.WriteLine("5. Кількість orders кожного customer:");
foreach (var (customer, count) in OrderStatistics.OrdersCountPerCustomer(sales))
    Console.WriteLine($"   {customer.Name}: {count}");
Console.WriteLine();

// 6
var allProducts = OrderStatistics.AllProducts(sales).ToList();
Console.WriteLine($"6. Усього позицій products у всіх orders: {allProducts.Count}, " +
                  $"унікальних: {allProducts.Distinct().Count()}");
Console.WriteLine($"   Унікальні: {string.Join(", ", allProducts.Select(p => p.Name).Distinct().OrderBy(n => n))}");
Console.WriteLine();

// 7
Console.WriteLine("7. Топ-3 products за проданою quantity:");
foreach (var (product, quantity) in OrderStatistics.TopProductsByQuantity(sales, 3))
    Console.WriteLine($"   {product.Name}: {quantity} шт.");
Console.WriteLine();

// 8
Console.WriteLine("8. Customers, які витратили більше 5000:");
foreach (var (customer, spent) in OrderStatistics.CustomersWhoSpentMoreThan(sales, 5000m))
    Console.WriteLine($"   {customer.Name}: {spent:F2} грн");
Console.WriteLine();

// 9
Console.WriteLine($"9. Чи існує order > 10000: {(OrderStatistics.AnyOrderAbove(sales, 10000m) ? "так" : "ні")}");
Console.WriteLine();

// 10
Console.WriteLine("10. Dictionary<CustomerId, decimal> із загальними витратами:");
foreach (var (customerId, total) in OrderStatistics.TotalSpentByCustomer(sales))
    Console.WriteLine($"   {customerId.ToString()[..8]} ({customerNames[customerId]}): {total:F2} грн");

string Describe(Order order) =>
    $"{order.Id.ToString()[..8]} | {order.Customer.Name} | {order.Total:F2} грн";
