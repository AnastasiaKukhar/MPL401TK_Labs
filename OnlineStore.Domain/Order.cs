using OnlineStore.Domain.Enums;
namespace OnlineStore.Domain;

public class Order
{
    private readonly List<OrderItem> _items = new(); //encapsulation

    // Бізнес-правило: замовлення на суму менше цієї оплатити не можна.
    public const decimal MinimumPaymentAmount = 50m;

    public Guid Id { get; } = Guid.NewGuid();
    public Customer Customer { get; }                       // composition
    public OrderStatus Status { get; private set; } = OrderStatus.Created;
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal Total => _items.Sum(i => i.Total);
    public decimal AmountPaid { get; private set; }    // сума, яку фактично сплачено (з урахуванням знижки)
    public Address? DeliveryAddress { get; set; }

    public Order(Customer customer)
    {
        Customer = customer ?? throw new ArgumentNullException(nameof(customer));
    }

    public void AddItem(Product product, int quantity)
    {
        // 1. Перевірка аргументів
        ArgumentNullException.ThrowIfNull(product);
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Кількість має бути більшою за 0.");

        // 2. Перевірка стану об'єкта
        EnsureModifiable();

        // 3. Лише тепер змінюємо стан

        var existing = _items.FirstOrDefault(i => i.Product.Id == product.Id);
        if (existing is null)
            _items.Add(new OrderItem(product, quantity));
        else
            existing.IncreaseQuantity(quantity);
    }

    public void RemoveItem(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        EnsureModifiable();

        var item = _items.FirstOrDefault(i => i.Product.Id == product.Id)
                   ?? throw new InvalidOperationException("Такого товару немає в замовленні.");
        _items.Remove(item);
    }

    // discountPolicy - необов'язкова політика знижки (delegate): приймає суму і повертає суму до сплати.
    public string Pay(IPaymentMethod paymentMethod, Func<decimal, decimal>? discountPolicy = null) // polymorphism
    {
        ArgumentNullException.ThrowIfNull(paymentMethod);

        // Спочатку всі перевірки, стан змінюється лише в кінці. Якщо щось пішло не так - Order лишається як був.
        EnsureCanBePaid();
        if (_items.Count == 0)
            throw new InvalidOperationException("Не можна оплатити порожнє замовлення.");

        var amount = discountPolicy?.Invoke(Total) ?? Total;
        if (amount < MinimumPaymentAmount)
            throw new DomainRuleViolationException(
                "MinimumPaymentAmount",
                $"Мінімальна сума оплати - {MinimumPaymentAmount:F2} грн, а до сплати {amount:F2} грн.");

        var receipt = paymentMethod.Pay(amount);   // polymorphic call (може кинути виняток - стан ще не змінено)

        AmountPaid = amount;
        Status = OrderStatus.Paid;
        return receipt;
    }

    public void Cancel()
    {
        switch (Status)
        {
            case OrderStatus.Created:
                Status = OrderStatus.Cancelled;
                return;
            case OrderStatus.Cancelled:
                throw new InvalidOperationException("Замовлення вже скасовано.");
            case OrderStatus.Paid:
                throw new InvalidOperationException("Оплачене замовлення не можна скасувати.");
            default:
                throw new InvalidOperationException($"Замовлення в статусі {Status} не можна скасувати.");
        }
    }

    private void EnsureCanBePaid()
    {
        switch (Status)
        {
            case OrderStatus.Created:
                return;
            case OrderStatus.Paid:
                throw new InvalidOperationException("Замовлення вже оплачено.");
            case OrderStatus.Cancelled:
                throw new InvalidOperationException("Скасоване замовлення не можна оплатити.");
            default:
                throw new InvalidOperationException($"Замовлення в статусі {Status} не можна оплатити.");
        }
    }

    private void EnsureModifiable()
    {
        if (Status != OrderStatus.Created)
            throw new InvalidOperationException($"Замовлення в статусі {Status} не можна змінювати.");
    }

    public string GetStatusDescription() => Status switch
    {
        OrderStatus.Created => "Створено",
        OrderStatus.Paid => "Оплачено",
        OrderStatus.Cancelled => "Скасовано",
        OrderStatus.Shipped => "Відправлено",
        OrderStatus.Delivered => "Доставлено",
        _ => "Невідомий статус"
    };

    public string GetOrderCategory() => Total switch
    {
       <500 => "Малий",
        < 5000 => "Середній",
        >= 5000 => "Великий",
    };

    public string GetDeliveryMethod() => (Status, Total) switch
    {
        
        (OrderStatus.Paid, >= 2000) => "Безкоштовна доставка",
        _ => "Невідомий метод доставки"
    };
}