namespace OnlineStore.Domain;

// Generic-репозиторій: один клас для будь-якого типу сутностей (Customer, Product, Order...).
// T - параметр типу, конкретний тип підставляється при створенні: new InMemoryRepository<Order>().
// where T : class - generic constraint: T може бути лише посилальним типом (клас, record).
public class InMemoryRepository<T> where T : class
{
    private readonly List<T> _items = [];

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
    }

    // Повертає true, якщо елемент знайдено і видалено.
    public bool Remove(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _items.Remove(item);
    }

    // Назовні віддаємо лише для читання, щоб список не можна було змінити в обхід Add/Remove.
    public IReadOnlyCollection<T> GetAll() => _items.AsReadOnly();
}
