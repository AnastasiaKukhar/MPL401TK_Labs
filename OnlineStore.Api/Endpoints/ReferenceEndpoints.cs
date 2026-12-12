using OnlineStore.Api.Contracts;
using OnlineStore.Domain;

namespace OnlineStore.Api.Endpoints;

// Допоміжні GET-маршрути: показують ідентифікатори покупців і товарів, потрібні для POST /orders.
public static class ReferenceEndpoints
{
    public static IEndpointRouteBuilder MapReferenceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/customers", (InMemoryRepository<Customer> customers) =>
            Results.Ok(customers.GetAll().Select(c => c.ToResponse()).ToList()));

        app.MapGet("/products", (InMemoryRepository<Product> products) =>
            Results.Ok(products.GetAll().Select(p => p.ToResponse()).ToList()));

        return app;
    }
}
