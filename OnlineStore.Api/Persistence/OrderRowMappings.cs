using OnlineStore.Api.Contracts;
using OnlineStore.Domain;
using OnlineStore.Domain.Enums;

namespace OnlineStore.Api.Persistence;

// Перетворення між domain entity Order і класами збереження OrderRow/OrderLineRow.
// Domain-модель при цьому НЕ змінюється: жодного public set заради EF Core, лише її публічні методи.
public static class OrderRowMappings
{
    // Order -> OrderRow (для збереження нового замовлення)
    public static OrderRow ToRow(this Order order, Guid customerId, Func<Product, Guid> productIdOf, DateTime createdAtUtc) => new()
    {
        Id = order.Id,
        CustomerId = customerId,
        Status = order.Status.ToString(),
        AmountPaid = order.AmountPaid,
        CreatedAtUtc = createdAtUtc,
        Lines = order.Items.Select(item => new OrderLineRow
        {
            Id = Guid.NewGuid(),
            OrderRowId = order.Id,
            ProductId = productIdOf(item.Product),
            ProductName = item.Product.Name,
            UnitPrice = item.Product.Price,   // ціна на момент замовлення
            Quantity = item.Quantity
        }).ToList()
    };

    // OrderRow -> response DTO. Customer має бути завантажений (Include).
    public static OrderResponse ToResponse(this OrderRow row) => row.ToResponse(row.Customer.Name);

    public static OrderResponse ToResponse(this OrderRow row, string customerName) => new(
        row.Id,
        row.CustomerId,
        customerName,
        row.Status,
        row.Lines.Sum(line => line.UnitPrice * line.Quantity),   // сума рахується в пам'яті: SQLite не підсумовує decimal
        row.AmountPaid,
        row.Lines
            .Select(line => new OrderItemResponse(line.ProductId, line.ProductName, line.UnitPrice, line.Quantity, line.UnitPrice * line.Quantity))
            .ToList());

    // OrderRow -> Order (для виконання доменних операцій, наприклад оплати).
    // Конструктор Order генерує новий Id і початковий статус Created, а встановити стан напряму не можна,
    // тому об'єкт відновлюється ВІДТВОРЕННЯМ допустимих переходів: створити -> додати позиції -> (оплатити | скасувати).
    // Так правила залишаються в domain-моделі, а її інкапсуляція не порушується.
    public static Order ToDomain(this OrderRow row)
    {
        var order = new Order(new Customer(row.Customer.Name, row.Customer.Email));

        foreach (var line in row.Lines)
            order.AddItem(new Product(line.ProductName, line.UnitPrice), line.Quantity);

        switch (row.Status)
        {
            case nameof(OrderStatus.Created):
                break;
            case nameof(OrderStatus.Paid):
                order.Pay(RestoredPayment.Instance);   // замовлення вже було оплачене раніше
                break;
            case nameof(OrderStatus.Cancelled):
                order.Cancel();
                break;
            default:
                throw new InvalidOperationException($"Замовлення в статусі {row.Status} не можна оплатити.");
        }

        return order;
    }

    // Службовий спосіб оплати лише для відновлення стану Paid: гроші повторно не списуються.
    private sealed class RestoredPayment : IPaymentMethod
    {
        public static readonly RestoredPayment Instance = new();

        public string Name => "Restored";

        public string Pay(decimal amount) => "restored";
    }
}
