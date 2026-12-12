using OnlineStore.Api.Contracts;
using OnlineStore.Api.Storage;
using OnlineStore.Domain;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Enums;

namespace OnlineStore.Api.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        // WithTags/WithName/WithSummary/Produces* потрапляють в OpenAPI-документ і описують контракт API
        var group = app.MapGroup("/orders").WithTags("Orders");

        group.MapGet("/", GetOrders)
            .WithName("GetOrders")
            .WithSummary("Список замовлень (необов'язковий фільтр ?status=Created|Paid|Shipped|Delivered|Cancelled)")
            .Produces<IReadOnlyList<OrderResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetOrder)           // {id:guid} - route parameter з обмеженням типу
            .WithName("GetOrder")
            .WithSummary("Замовлення за ідентифікатором")
            .Produces<OrderResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateOrder)
            .WithName("CreateOrder")
            .WithSummary("Створити замовлення")
            .Produces<OrderResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPost("/{id:guid}/pay", PayOrder)
            .WithName("PayOrder")
            .WithSummary("Оплатити замовлення (card або bank-transfer)")
            .Produces<PayOrderResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    // Параметри обробників (store, service...) підставляє DI-контейнер, а id і request беруться із запиту.

    private static IResult GetOrders(string? status, InMemoryOrderStore store)
    {
        // Додаткове завдання: фільтр за статусом. Параметр status береться з рядка запиту (?status=Paid).
        if (status is null)
            return Results.Ok(store.Query(_ => true, order => order.ToResponse()));

        var name = Enum.GetNames<OrderStatus>()
            .FirstOrDefault(n => string.Equals(n, status, StringComparison.OrdinalIgnoreCase));
        if (name is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = [$"Unknown status. Allowed values: {string.Join(", ", Enum.GetNames<OrderStatus>())}."]
            });
        }

        var parsed = Enum.Parse<OrderStatus>(name);
        return Results.Ok(store.Query(order => order.Status == parsed, order => order.ToResponse()));
    }

    private static IResult GetOrder(Guid id, InMemoryOrderStore store) =>
        store.TryExecute(id, order => order.ToResponse(), out var response)
            ? Results.Ok(response)
            : OrderNotFound(id);

    private static IResult CreateOrder(
        CreateOrderRequest request,
        InMemoryRepository<Customer> customers,
        InMemoryRepository<Product> products,
        InMemoryOrderStore store)
    {
        // 1. Перевірка вхідних даних: 400 Bad Request
        var errors = new Dictionary<string, string[]>();

        var customer = customers.GetAll().FirstOrDefault(c => c.Id == request.CustomerId);
        if (customer is null)
            errors["customerId"] = ["Customer not found."];

        var items = request.Items;
        var resolved = new List<(Product Product, int Quantity)>();
        if (items is null || items.Count == 0)
        {
            errors["items"] = ["Order must contain at least one item."];
        }
        else
        {
            for (var i = 0; i < items.Count; i++)
            {
                var product = products.GetAll().FirstOrDefault(p => p.Id == items[i].ProductId);
                if (product is null)
                    errors[$"items[{i}].productId"] = ["Product not found."];
                if (items[i].Quantity <= 0)
                    errors[$"items[{i}].quantity"] = ["Quantity must be greater than zero."];

                if (product is not null && items[i].Quantity > 0)
                    resolved.Add((product, items[i].Quantity));
            }
        }

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        // 2. Створення через domain-модель (її власні перевірки теж діють)
        var order = new Order(customer!);
        foreach (var (product, quantity) in resolved)
            order.AddItem(product, quantity);

        var response = order.ToResponse();
        store.Add(order);

        // 201 Created + заголовок Location на новий ресурс
        return Results.Created($"/orders/{order.Id}", response);
    }

    private static IResult PayOrder(
        Guid id,
        PayOrderRequest request,
        OrderApplicationService service,
        InMemoryOrderStore store)
    {
        // 1. Спосіб оплати з тіла запиту: 400, якщо дані некоректні
        IPaymentMethod payment;
        try
        {
            payment = request.Method?.ToLowerInvariant() switch
            {
                "card" => new CardPayment(request.Account ?? ""),
                "bank-transfer" => new BankTransferPayment(request.Account ?? ""),
                _ => throw new ArgumentException("Method must be 'card' or 'bank-transfer'.", "method")
            };
        }
        catch (ArgumentException ex)
        {
            // Ключ помилки відповідає полю запиту (method або account); номер картки у відповідь не повертається
            var field = ex.ParamName == "method" ? "method" : "account";
            return Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [WithoutParameterSuffix(ex.Message)] });
        }

        // 2. Оплата через прикладний сервіс з лабораторної №10 (перевірки, журнал, повідомлення)
        try
        {
            return store.TryExecute(
                id,
                order => new PayOrderResponse(service.PayOrder(order, payment), order.ToResponse()),
                out var response)
                ? Results.Ok(response)
                : OrderNotFound(id);
        }
        catch (InvalidOperationException ex)
        {
            // повторна оплата, скасоване або порожнє замовлення: конфлікт із поточним станом
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Order cannot be paid", detail: ex.Message);
        }
        catch (DomainRuleViolationException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Business rule violated",
                detail: ex.Message,
                extensions: new Dictionary<string, object?> { ["ruleName"] = ex.RuleName });
        }
    }

    // ArgumentException додає до повідомлення " (Parameter 'x')": у відповіді API це зайве
    private static string WithoutParameterSuffix(string message)
    {
        var index = message.IndexOf(" (Parameter", StringComparison.Ordinal);
        return index < 0 ? message : message[..index];
    }

    private static IResult OrderNotFound(Guid id) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Order not found",
            detail: $"Order {id} does not exist.");
}
