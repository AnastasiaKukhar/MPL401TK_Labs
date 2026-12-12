using OnlineStore.Domain.Notifications;

namespace OnlineStore.Tests.Fakes;

// Fake: імітує збій надсилання повідомлення.
internal sealed class ThrowingNotificationService : INotificationService
{
    public void Send(string recipient, string message) =>
        throw new InvalidOperationException("notification channel unavailable");
}
