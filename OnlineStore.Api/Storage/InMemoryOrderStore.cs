using OnlineStore.Domain;

namespace OnlineStore.Api.Storage;

// Сховище замовлень в оперативній пам'яті (до лабораторної №12). Після перезапуску дані зникають.
//
// API обробляє запити паралельно, а Order і List<T> не є потокобезпечними. Тому всі звернення
// до колекції й до самих замовлень виконуються під одним замком. Це виключає, наприклад,
// дві одночасні оплати одного замовлення.
public sealed class InMemoryOrderStore
{
    private readonly object _gate = new();
    private readonly List<Order> _orders = new();

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        lock (_gate)
            _orders.Add(order);
    }

    // Фільтрує й одразу перетворює замовлення (під замком), повертає незалежну копію результатів
    public IReadOnlyList<TResult> Query<TResult>(Func<Order, bool> filter, Func<Order, TResult> map)
    {
        lock (_gate)
            return _orders.Where(filter).Select(map).ToList();
    }

    // Знаходить замовлення й виконує над ним дію під замком. false, якщо замовлення не існує.
    public bool TryExecute<TResult>(Guid id, Func<Order, TResult> action, out TResult? result)
    {
        lock (_gate)
        {
            var order = _orders.FirstOrDefault(o => o.Id == id);
            if (order is null)
            {
                result = default;
                return false;
            }

            result = action(order);
            return true;
        }
    }
}
