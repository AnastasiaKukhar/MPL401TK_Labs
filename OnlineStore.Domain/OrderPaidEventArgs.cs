namespace OnlineStore.Domain;

// Дані події OrderPaid: стандартний .NET event pattern (клас-нащадок EventArgs).
public class OrderPaidEventArgs : EventArgs
{
    public Order Order { get; }
    public string Receipt { get; }

    public OrderPaidEventArgs(Order order, string receipt)
    {
        Order = order ?? throw new ArgumentNullException(nameof(order));
        Receipt = receipt ?? throw new ArgumentNullException(nameof(receipt));
    }
}
