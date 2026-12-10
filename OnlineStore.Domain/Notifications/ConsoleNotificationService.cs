namespace OnlineStore.Domain.Notifications;

// Реалізація 1: виводить повідомлення в консоль.
public sealed class ConsoleNotificationService : INotificationService
{
    public void Send(string recipient, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        Console.WriteLine($"  [Повідомлення -> {recipient}] {message}");
    }
}
