namespace OnlineStore.Domain.Notifications;

// Реалізація 2: запам'ятовує повідомлення в колекції. Зручна для тестів і для демонстрації
// заміни реалізації: нічого не виводить, але дозволяє перевірити, що саме було надіслано.
public sealed class InMemoryNotificationService : INotificationService
{
    private readonly List<Notification> _sent = new();

    public IReadOnlyList<Notification> Sent => _sent;

    public void Send(string recipient, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _sent.Add(new Notification(recipient, message));
    }
}
