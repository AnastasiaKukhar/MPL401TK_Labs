namespace OnlineStore.Domain.Reports;

public static class OrderReportExtensions
{
    // Перетворює Order на звітний запис, беручи актуальні значення з Order і пов'язаного Customer.
    public static OrderReport ToReport(this Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return new OrderReport(
            order.Id,
            order.Customer.Name,
            order.Total,
            order.Status.ToString(),
            order.Items.Count);
    }
}
