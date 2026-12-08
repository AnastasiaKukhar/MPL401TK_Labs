namespace OnlineStore.Domain;

// LINQ-запити варіанта 1 (Інтернет-магазин).
// Усі методи приймають IEnumerable<Order>: їм байдуже, де зберігаються замовлення (List, масив, репозиторій).
public static class OrderStatistics
{
    // 1. Where: усі orders з Total > threshold
    public static IEnumerable<Order> OrdersAbove(IEnumerable<Order> orders, decimal threshold) =>
        orders.Where(o => o.Total > threshold);

    // 2. OrderByDescending + Take: топ-N найдорожчих orders
    public static IEnumerable<Order> TopExpensiveOrders(IEnumerable<Order> orders, int count) =>
        orders.OrderByDescending(o => o.Total).Take(count);

    // 3. Sum: загальна сума продажів
    public static decimal TotalSales(IEnumerable<Order> orders) =>
        orders.Sum(o => o.Total);

    // 4. Average: середня вартість order (Average кидає виняток на порожній послідовності, тому перевіряємо Any)
    public static decimal AverageOrderValue(IEnumerable<Order> orders) =>
        orders.Any() ? orders.Average(o => o.Total) : 0m;

    // 5. GroupBy: кількість orders кожного customer
    public static IEnumerable<(Customer Customer, int OrdersCount)> OrdersCountPerCustomer(IEnumerable<Order> orders) =>
        orders
            .GroupBy(o => o.Customer)
            .Select(g => (Customer: g.Key, OrdersCount: g.Count()))
            .OrderByDescending(x => x.OrdersCount)
            .ThenBy(x => x.Customer.Name);

    // 6. SelectMany: усі products з усіх orders (один продукт повторюється, якщо його купували кілька разів)
    public static IEnumerable<Product> AllProducts(IEnumerable<Order> orders) =>
        orders
            .SelectMany(o => o.Items)
            .Select(i => i.Product);

    // 7. SelectMany + GroupBy + Sum: топ-N products за проданою quantity
    public static IEnumerable<(Product Product, int Quantity)> TopProductsByQuantity(IEnumerable<Order> orders, int count) =>
        orders
            .SelectMany(o => o.Items)
            .GroupBy(i => i.Product)
            .Select(g => (Product: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .OrderByDescending(x => x.Quantity)
            .ThenBy(x => x.Product.Name)
            .Take(count);

    // 8. GroupBy + Sum + Where: customers, які витратили більше threshold
    public static IEnumerable<(Customer Customer, decimal Spent)> CustomersWhoSpentMoreThan(IEnumerable<Order> orders, decimal threshold) =>
        orders
            .GroupBy(o => o.Customer)
            .Select(g => (Customer: g.Key, Spent: g.Sum(o => o.Total)))
            .Where(x => x.Spent > threshold)
            .OrderByDescending(x => x.Spent);

    // 9. Any: чи існує order з Total > threshold
    public static bool AnyOrderAbove(IEnumerable<Order> orders, decimal threshold) =>
        orders.Any(o => o.Total > threshold);

    // 10. ToDictionary: CustomerId -> загальні витрати customer
    public static Dictionary<Guid, decimal> TotalSpentByCustomer(IEnumerable<Order> orders) =>
        orders
            .GroupBy(o => o.Customer.Id)
            .ToDictionary(g => g.Key, g => g.Sum(o => o.Total));
}
