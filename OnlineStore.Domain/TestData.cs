using OnlineStore.Domain.Enums;

namespace OnlineStore.Domain;

// Helper-методи, які формують тестові дані для LINQ-запитів:
// 8 покупців, 12 товарів, 24 замовлення (разом 44 сутності).
public static class TestData
{
    public static InMemoryRepository<Customer> CreateCustomers()
    {
        var repository = new InMemoryRepository<Customer>();
        repository.Add(new Customer("Анастасія Кухар", "anastasia@example.com"));
        repository.Add(new Customer("Олег Шевченко", "oleg@example.com"));
        repository.Add(new Customer("Марія Коваленко", "maria@example.com"));
        repository.Add(new Customer("Іван Бондаренко", "ivan@example.com"));
        repository.Add(new Customer("Софія Мельник", "sofia@example.com"));
        repository.Add(new Customer("Андрій Ткаченко", "andrii@example.com"));
        repository.Add(new Customer("Наталія Кравчук", "natalia@example.com"));
        repository.Add(new Customer("Дмитро Лисенко", "dmytro@example.com"));
        return repository;
    }

    public static InMemoryRepository<Product> CreateProducts()
    {
        var repository = new InMemoryRepository<Product>();
        repository.Add(new Product("Ноутбук", 25000m));
        repository.Add(new Product("Смартфон", 18000m));
        repository.Add(new Product("Планшет", 12000m));
        repository.Add(new Product("Монітор", 8500m));
        repository.Add(new Product("Навушники", 2500m));
        repository.Add(new Product("Клавіатура", 1800m));
        repository.Add(new Product("Рюкзак", 1500m));
        repository.Add(new Product("Веб-камера", 1200m));
        repository.Add(new Product("Зарядний пристрій", 700m));
        repository.Add(new Product("Мишка", 500m));
        repository.Add(new Product("USB-флешка", 350m));
        repository.Add(new Product("Чохол", 100m));
        return repository;
    }

    // План замовлень: (індекс покупця, [(індекс товару, кількість)], статус).
    // Індекси - це позиції у списках, які створюють CreateCustomers() і CreateProducts().
    // Суми навмисно різні (від 100 до 26 800 грн), щоб фільтри в запитах працювали вибірково.
    private static readonly (int Customer, (int Product, int Quantity)[] Items, OrderStatus Status)[] OrderPlan =
    [
        (0, [(0, 1), (9, 1)], OrderStatus.Paid),
        (1, [(9, 1), (11, 2)], OrderStatus.Paid),
        (2, [(4, 1), (5, 1)], OrderStatus.Paid),
        (3, [(11, 1), (10, 1)], OrderStatus.Paid),
        (4, [(1, 1), (8, 1)], OrderStatus.Paid),
        (5, [(10, 2), (9, 1)], OrderStatus.Paid),
        (6, [(3, 1), (4, 2)], OrderStatus.Paid),
        (7, [(8, 1), (11, 3)], OrderStatus.Paid),
        (0, [(6, 1), (7, 1)], OrderStatus.Paid),
        (2, [(2, 1)], OrderStatus.Paid),
        (3, [(5, 1), (10, 1)], OrderStatus.Paid),
        (3, [(9, 2), (11, 1)], OrderStatus.Paid),
        (4, [(4, 2), (8, 2)], OrderStatus.Paid),
        (5, [(10, 1), (11, 2)], OrderStatus.Paid),
        (6, [(7, 1), (9, 1)], OrderStatus.Paid),
        (7, [(0, 1), (5, 1)], OrderStatus.Paid),
        (1, [(4, 1)], OrderStatus.Paid),
        (3, [(11, 1)], OrderStatus.Paid),
        (2, [(1, 1)], OrderStatus.Created),
        (5, [(6, 2)], OrderStatus.Created),
        (0, [(3, 1)], OrderStatus.Created),
        (4, [(0, 1)], OrderStatus.Cancelled),
        (6, [(2, 1)], OrderStatus.Cancelled),
        (7, [(10, 3)], OrderStatus.Cancelled),
    ];

    public static InMemoryRepository<Order> CreateOrders(
        IReadOnlyCollection<Customer> customers,
        IReadOnlyCollection<Product> products)
    {
        var customerList = customers.ToList();
        var productList = products.ToList();

        IPaymentMethod card = new CardPayment("4111 1111 1111 1111");
        IPaymentMethod transfer = new BankTransferPayment("UA213223130000026007233566001");

        var repository = new InMemoryRepository<Order>();

        for (var i = 0; i < OrderPlan.Length; i++)
        {
            var (customerIndex, items, status) = OrderPlan[i];

            var order = new Order(customerList[customerIndex]);
            foreach (var (productIndex, quantity) in items)
                order.AddItem(productList[productIndex], quantity);

            if (status == OrderStatus.Paid)
                order.Pay(i % 2 == 0 ? card : transfer);    // оплата різними способами
            else if (status == OrderStatus.Cancelled)
                order.Cancel();
            // Created: залишається неоплаченим

            repository.Add(order);
        }

        return repository;
    }
}
