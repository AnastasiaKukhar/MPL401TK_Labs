using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Persistence;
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

    // Параметри обробників (db, service...) підставляє DI-контейнер; CancellationToken скасовується, якщо клієнт обірвав запит.

    // Захист від одночасної оплати одного замовлення: "завантажити -> оплатити -> зберегти" виконується по черзі.
    // (Простий замок в межах одного процесу; для кількох екземплярів API потрібна оптимістична конкурентність.)
    private static readonly SemaphoreSlim PayLock = new(1, 1);

    private static async Task<IResult> GetOrders(string? status, OnlineStoreDbContext db, CancellationToken ct)
    {
        // Фільтр за статусом: параметр береться з рядка запиту (?status=Paid)
        string? statusName = null;
        if (status is not null)
        {
            statusName = Enum.GetNames<OrderStatus>()
                .FirstOrDefault(n => string.Equals(n, status, StringComparison.OrdinalIgnoreCase));
            if (statusName is null)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["status"] = [$"Unknown status. Allowed values: {string.Join(", ", Enum.GetNames<OrderStatus>())}."]
                });
            }
        }

        // AsNoTracking: запит лише читає дані, тому EF Core не відстежує зміни об'єктів (швидше й дешевше).
        // Include завантажує пов'язані дані: покупця й позиції.
        IQueryable<OrderRow> query = db.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Lines);

        // LINQ to Entities: умова перетворюється на SQL (WHERE Status = ...)
        if (statusName is not null)
            query = query.Where(o => o.Status == statusName);

        var rows = await query.OrderBy(o => o.CreatedAtUtc).ToListAsync(ct);

        return Results.Ok(rows.Select(row => row.ToResponse()).ToList());
    }

    private static async Task<IResult> GetOrder(Guid id, OnlineStoreDbContext db, CancellationToken ct)
    {
        var row = await db.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        return row is null ? OrderNotFound(id) : Results.Ok(row.ToResponse());
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        OnlineStoreDbContext db,
        CancellationToken ct)
    {
        // 1. Перевірка вхідних даних за таблицями Customers і Products: 400 Bad Request
        var errors = new Dictionary<string, string[]>();

        var customerRow = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct);
        if (customerRow is null)
            errors["customerId"] = ["Customer not found."];

        var items = request.Items;
        var productRows = new Dictionary<Guid, ProductRow>();
        if (items is null || items.Count == 0)
        {
            errors["items"] = ["Order must contain at least one item."];
        }
        else
        {
            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            productRows = await db.Products.AsNoTracking().Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

            for (var i = 0; i < items.Count; i++)
            {
                if (!productRows.ContainsKey(items[i].ProductId))
                    errors[$"items[{i}].productId"] = ["Product not found."];
                if (items[i].Quantity <= 0)
                    errors[$"items[{i}].quantity"] = ["Quantity must be greater than zero."];
            }
        }

        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        // 2. Замовлення створюється через domain-модель (її правила діють), а до бази зберігається клас OrderRow
        var order = new Order(new Customer(customerRow!.Name, customerRow.Email));
        var domainProducts = new Dictionary<Guid, Product>();
        var rowIdByProduct = new Dictionary<Product, Guid>(ReferenceEqualityComparer.Instance);
        foreach (var item in items!)
        {
            if (!domainProducts.TryGetValue(item.ProductId, out var product))
            {
                var productRow = productRows[item.ProductId];
                product = new Product(productRow.Name, productRow.Price);
                domainProducts[item.ProductId] = product;
                rowIdByProduct[product] = item.ProductId;
            }

            order.AddItem(product, item.Quantity);
        }

        var orderRow = order.ToRow(customerRow.Id, product => rowIdByProduct[product], DateTime.UtcNow);

        db.Orders.Add(orderRow);              // позначає OrderRow і всі його позиції як нові
        await db.SaveChangesAsync(ct);        // один INSERT-пакет у транзакції: замовлення + позиції

        // 201 Created + заголовок Location на новий ресурс
        return Results.Created($"/orders/{orderRow.Id}", orderRow.ToResponse(customerRow.Name));
    }

    private static async Task<IResult> PayOrder(
        Guid id,
        PayOrderRequest request,
        OrderApplicationService service,
        OnlineStoreDbContext db,
        CancellationToken ct)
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

        await PayLock.WaitAsync(ct);
        try
        {
            // 2. Тут запис відстежується (без AsNoTracking): зміни Status і AmountPaid збереже SaveChangesAsync
            var row = await db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == id, ct);
            if (row is null)
                return OrderNotFound(id);

            // 3. Оплата через прикладний сервіс з лабораторної №10 (перевірки, журнал, повідомлення)
            string receipt;
            try
            {
                var order = row.ToDomain();
                receipt = service.PayOrder(order, payment);

                row.Status = order.Status.ToString();
                row.AmountPaid = order.AmountPaid;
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

            await db.SaveChangesAsync(ct);   // UPDATE Orders SET Status = ..., AmountPaid = ...

            return Results.Ok(new PayOrderResponse(receipt, row.ToResponse()));
        }
        finally
        {
            PayLock.Release();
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
