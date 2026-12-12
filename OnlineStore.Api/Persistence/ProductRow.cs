namespace OnlineStore.Api.Persistence;

// Таблиця Products (довідник товарів).
public sealed class ProductRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
