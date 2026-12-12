using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Contracts;
using OnlineStore.Api.Persistence;

namespace OnlineStore.Api.Endpoints;

// Допоміжні GET-маршрути: показують ідентифікатори покупців і товарів, потрібні для POST /orders.
public static class ReferenceEndpoints
{
    public static IEndpointRouteBuilder MapReferenceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/customers", async (OnlineStoreDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Customers
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new CustomerResponse(c.Id, c.Name, c.Email))
                    .ToListAsync(ct)))
            .WithName("GetCustomers")
            .WithTags("Reference")
            .WithSummary("Покупці (ідентифікатори для POST /orders)")
            .Produces<IReadOnlyList<CustomerResponse>>(StatusCodes.Status200OK);

        app.MapGet("/products", async (OnlineStoreDbContext db, CancellationToken ct) =>
                Results.Ok(await db.Products
                    .AsNoTracking()
                    .OrderBy(p => p.Name)
                    .Select(p => new ProductResponse(p.Id, p.Name, p.Price))
                    .ToListAsync(ct)))
            .WithName("GetProducts")
            .WithTags("Reference")
            .WithSummary("Товари (ідентифікатори для POST /orders)")
            .Produces<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK);

        return app;
    }
}
