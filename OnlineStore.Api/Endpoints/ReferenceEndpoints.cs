using OnlineStore.Api.Contracts;
using OnlineStore.Domain;

namespace OnlineStore.Api.Endpoints;

// Допоміжні GET-маршрути: показують ідентифікатори покупців і товарів, потрібні для POST /orders.
public static class ReferenceEndpoints
{
    public static IEndpointRouteBuilder MapReferenceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/customers", (InMemoryRepository<Customer> customers) =>
                Results.Ok(customers.GetAll().Select(c => c.ToResponse()).ToList()))
            .WithName("GetCustomers")
            .WithTags("Reference")
            .WithSummary("Покупці (ідентифікатори для POST /orders)")
            .Produces<IReadOnlyList<CustomerResponse>>(StatusCodes.Status200OK);

        app.MapGet("/products", (InMemoryRepository<Product> products) =>
                Results.Ok(products.GetAll().Select(p => p.ToResponse()).ToList()))
            .WithName("GetProducts")
            .WithTags("Reference")
            .WithSummary("Товари (ідентифікатори для POST /orders)")
            .Produces<IReadOnlyList<ProductResponse>>(StatusCodes.Status200OK);

        return app;
    }
}
