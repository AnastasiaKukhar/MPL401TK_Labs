namespace OnlineStore.Api.Persistence;

// Таблиця Orders. Зв'язки:
//   Customer -> Orders : багато замовлень одного покупця (CustomerId - зовнішній ключ)
//   Orders -> Lines    : одне замовлення має багато позицій (one-to-many)
public sealed class OrderRow
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }
    public CustomerRow Customer { get; set; } = null!;   // navigation property (заповнюється через Include)

    // Статус зберігається рядком (Created, Paid, ...), так його видно прямо в базі
    public string Status { get; set; } = "";

    // Сума, яку фактично сплачено (0, поки замовлення не оплачене)
    public decimal AmountPaid { get; set; }

    // Час створення (UTC): за ним впорядковується список
    public DateTime CreatedAtUtc { get; set; }

    public List<OrderLineRow> Lines { get; set; } = new();
}
