namespace OnlineStore.Api.Persistence;

// Таблиця OrderLines: позиція замовлення.
// Назва й ціна товару копіюються в позицію на момент замовлення (snapshot):
// пізніша зміна ціни в довіднику не змінює вже оформлені замовлення.
public sealed class OrderLineRow
{
    public Guid Id { get; set; }

    // Зовнішній ключ на OrderRow
    public Guid OrderRowId { get; set; }

    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
