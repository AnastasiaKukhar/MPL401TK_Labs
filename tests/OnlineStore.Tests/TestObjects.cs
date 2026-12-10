using OnlineStore.Domain;

namespace OnlineStore.Tests;

// Допоміжні методи, які щоразу створюють НОВІ об'єкти.
// Тести не ділять між собою жодного стану, тому не залежать від порядку запуску.
internal static class TestObjects
{
    public static Customer CreateCustomer() => new("Test Customer", "test@example.com");

    public static Product CreateLaptop() => new("Laptop", 25000m);

    public static Product CreateMouse() => new("Mouse", 500m);

    // Замовлення у стані Created з одним товаром на 25000 грн, яке можна оплатити
    public static Order CreatePayableOrder()
    {
        var order = new Order(CreateCustomer());
        order.AddItem(CreateLaptop(), 1);
        return order;
    }
}
