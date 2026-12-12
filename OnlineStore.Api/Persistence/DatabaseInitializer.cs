using Microsoft.EntityFrameworkCore;
using OnlineStore.Domain;

namespace OnlineStore.Api.Persistence;

public static class DatabaseInitializer
{
    // Викликається один раз при старті: застосовує міграції і заповнює порожню базу тестовими даними.
    // Покупці й товари зберігаються в базі, тому їхні Id однакові після кожного перезапуску.
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OnlineStoreDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");

        // Застосовує міграції, яких ще немає в базі (це робить і команда dotnet ef database update)
        await db.Database.MigrateAsync();

        if (!(await db.Database.GetAppliedMigrationsAsync()).Any())
        {
            logger.LogWarning("No EF Core migrations found. Create one: dotnet ef migrations add InitialCreate --project OnlineStore.Api");
            return;
        }

        logger.LogInformation("SQLite database: {DataSource}", db.Database.GetDbConnection().DataSource);

        if (await db.Customers.AnyAsync())
            return;   // база вже заповнена: після перезапуску дані зберігаються

        var customers = TestData.CreateCustomers().GetAll();
        var products = TestData.CreateProducts().GetAll();
        var orders = TestData.CreateOrders(customers, products).GetAll();

        db.Customers.AddRange(customers.Select(c => new CustomerRow { Id = c.Id, Name = c.Name, Email = c.Email }));
        db.Products.AddRange(products.Select(p => new ProductRow { Id = p.Id, Name = p.Name, Price = p.Price }));

        var firstOrderTime = DateTime.UtcNow.AddMinutes(-orders.Count);
        db.Orders.AddRange(orders.Select((order, index) =>
            order.ToRow(order.Customer.Id, product => product.Id, firstOrderTime.AddMinutes(index))));

        await db.SaveChangesAsync();
        logger.LogInformation("Database seeded: {Customers} customers, {Products} products, {Orders} orders", customers.Count, products.Count, orders.Count);
    }
}
