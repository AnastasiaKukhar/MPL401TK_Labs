namespace OnlineStore.Domain;

// Бізнес-правила у вигляді Predicate<T>: приймає об'єкт і завжди повертає bool.
public static class OrderRules
{
    public const decimal LargeOrderThreshold = 5000m;

    public static readonly Predicate<Order> IsLarge = order => order.Total >= LargeOrderThreshold;
}
