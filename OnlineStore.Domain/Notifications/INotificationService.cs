namespace OnlineStore.Domain.Notifications;

// Абстракція зовнішньої залежності: "надіслати повідомлення".
// Прикладний сервіс знає лише цей інтерфейс і не знає, куди саме потрапить повідомлення
// (консоль, e-mail, колекція в тесті). Це і є DIP: залежність від абстракції, а не від реалізації.
public interface INotificationService
{
    void Send(string recipient, string message);
}
