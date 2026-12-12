using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Endpoints;
using OnlineStore.Api.Persistence;
using OnlineStore.Api.Storage;
using OnlineStore.Domain;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Notifications;

var builder = WebApplication.CreateBuilder(args);

// ---------- OpenAPI і формат помилок ----------
builder.Services.AddOpenApi();        // генерує опис API (OpenAPI document)
builder.Services.AddProblemDetails(); // помилки у стандартному форматі application/problem+json

// ---------- Dependency Injection ----------
// Сервіси з лабораторної №10: залежності OrderApplicationService (INotificationService, ILogger<T>) підставляє контейнер
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddTransient<OrderApplicationService>();

// ---------- База даних: EF Core + SQLite ----------
// AddDbContext реєструє контекст як Scoped (один на HTTP-запит); рядок підключення беремо з appsettings.json
builder.Services.AddDbContext<OnlineStoreDbContext>(options =>
    options.UseSqlite(ConnectionStringResolver.ResolveSqlite(
        builder.Configuration.GetConnectionString("Default"),
        builder.Environment.ContentRootPath)));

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

app.UseExceptionHandler();   // необроблений виняток -> 500 у форматі ProblemDetails, без стека викликів
app.UseStatusCodePages();    // порожні відповіді 404/405 теж стають ProblemDetails

if (app.Environment.IsDevelopment())
    app.MapOpenApi();        // документ OpenAPI: /openapi/v1.json

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health")
    .WithSummary("Перевірка, що API працює");
app.MapOrderEndpoints();
app.MapReferenceEndpoints();

app.Run();
