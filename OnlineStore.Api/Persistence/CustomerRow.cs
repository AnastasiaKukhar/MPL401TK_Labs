namespace OnlineStore.Api.Persistence;

// Клас збереження (persistence model): проста структура даних для таблиці Customers.
// Це НЕ domain entity Customer: правила й інкапсуляція лишаються в OnlineStore.Domain,
// а EF Core працює лише з цими класами (public set потрібні тільки їм).
public sealed class CustomerRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}
