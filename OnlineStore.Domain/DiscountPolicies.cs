namespace OnlineStore.Domain;

// Політики знижок: Func<decimal, decimal> приймає суму замовлення і повертає суму до сплати.
// Кожна політика - це lambda expression, яку можна передати як параметр (наприклад, в Order.Pay).
public static class DiscountPolicies
{
    public static readonly Func<decimal, decimal> NoDiscount = total => total;

    public static readonly Func<decimal, decimal> TenPercentDiscount = total => total * 0.9m;

    public static readonly Func<decimal, decimal> TwentyPercentDiscount = total => total * 0.8m;
}
