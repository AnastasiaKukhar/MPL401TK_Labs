namespace OnlineStore.Domain;

// Extension methods додають можливості класу Order без зміни його вихідного коду.
// Вони бачать лише public-члени Order (до private-полів доступу немає).
public static class OrderExtensions
{
    // Класичний extension method: перший параметр з this.
    public static bool IsLargeOrder(this Order order) => OrderRules.IsLarge(order);

    public static string GetSummary(this Order order) =>
        $"Замовлення {order.Id.ToString()[..8]} | {order.Customer.Name} | " +
        $"{order.Items.Count} поз. | {order.Total:F2} грн | {order.GetStatusDescription()}";

    // Додаткове завдання: extension member через C# 14 extension block.
    extension(Order order)
    {
        public int TotalQuantity => order.Items.Sum(i => i.Quantity);
    }
}
