using OnlineStore.Domain;

namespace OnlineStore.Api.Contracts;

// Перетворення domain entity -> response DTO. Назовні потрапляють копії даних, а не самі об'єкти.
public static class OrderMappings
{
    public static OrderResponse ToResponse(this Order order) => new(
        order.Id,
        order.Customer.Id,
        order.Customer.Name,
        order.Status.ToString(),
        order.Total,
        order.AmountPaid,
        order.Items
            .Select(i => new OrderItemResponse(i.Product.Id, i.Product.Name, i.Product.Price, i.Quantity, i.Total))
            .ToList());

    public static CustomerResponse ToResponse(this Customer customer) =>
        new(customer.Id, customer.Name, customer.Email);

    public static ProductResponse ToResponse(this Product product) =>
        new(product.Id, product.Name, product.Price);
}
