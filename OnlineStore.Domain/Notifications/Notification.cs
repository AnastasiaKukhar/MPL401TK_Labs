namespace OnlineStore.Domain.Notifications;

// Одне надіслане повідомлення (використовується InMemoryNotificationService).
public sealed record Notification(string Recipient, string Message);
