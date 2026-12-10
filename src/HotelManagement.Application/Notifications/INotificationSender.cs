namespace HotelManagement.Application.Notifications;

public interface INotificationSender
{
    Task Send(NotificationMessage message, CancellationToken ct);
}

public sealed record NotificationMessage(string To, string Subject, string Body, string Trigger);
