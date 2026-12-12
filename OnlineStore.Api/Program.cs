using OnlineStore.Api.Endpoints;
using OnlineStore.Api.Storage;
using OnlineStore.Domain;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Notifications;

var builder = WebApplication.CreateBuilder(args);

// ---------- Dependency Injection ----------
// Сервіси з лабораторної №10: залежності OrderApplicationService (INotificationService, ILogger<T>) підставляє контейнер
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddTransient<OrderApplicationService>();

// Довідники (тільки читання) і сховище замовлень в пам'яті, заповнені тестовими даними з попередніх лабораторних
builder.Services.AddSingleton(_ => TestData.CreateCustomers());
builder.Services.AddSingleton(_ => TestData.CreateProducts());
builder.Services.AddSingleton(sp =>
{
    var customers = sp.GetRequiredService<InMemoryRepository<Customer>>();
    var products = sp.GetRequiredService<InMemoryRepository<Product>>();

    var store = new InMemoryOrderStore();
    foreach (var order in TestData.CreateOrders(customers.GetAll(), products.GetAll()).GetAll())
        store.Add(order);

    return store;
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapOrderEndpoints();
app.MapReferenceEndpoints();

app.Run();
