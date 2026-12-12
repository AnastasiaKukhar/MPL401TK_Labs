namespace OnlineStore.Api.Contracts;

// ---------- Запити (request DTO) ----------
// Клієнт передає лише ідентифікатори й прості значення. Він не отримує доступу до внутрішніх колекцій
// і статусів domain entities: статус замовлення змінюється тільки через методи предметної моделі.

public sealed record OrderItemRequest(Guid ProductId, int Quantity);

public sealed record CreateOrderRequest(Guid CustomerId, IReadOnlyList<OrderItemRequest>? Items);

// Method: "card" або "bank-transfer"; Account: номер картки або IBAN
public sealed record PayOrderRequest(string? Method, string? Account);

// ---------- Відповіді (response DTO) ----------

public sealed record OrderItemResponse(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal Total);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string Status,
    decimal Total,
    decimal AmountPaid,
    IReadOnlyList<OrderItemResponse> Items);

public sealed record PayOrderResponse(string Receipt, OrderResponse Order);

public sealed record CustomerResponse(Guid Id, string Name, string Email);

public sealed record ProductResponse(Guid Id, string Name, decimal Price);
