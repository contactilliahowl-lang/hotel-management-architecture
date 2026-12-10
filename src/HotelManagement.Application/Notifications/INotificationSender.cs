namespace HotelManagement.Application.Notifications;

/// <summary>Порт відправлення повідомлень гостям (email, SMS...). Реалізація - в Infrastructure.</summary>
public interface INotificationSender
{
    Task Send(NotificationMessage message, CancellationToken ct);
}

/// <param name="Trigger">Назва події, що спричинила повідомлення.</param>
public sealed record NotificationMessage(string To, string Subject, string Body, string Trigger);
