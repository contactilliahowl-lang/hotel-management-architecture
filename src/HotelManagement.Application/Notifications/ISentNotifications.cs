namespace HotelManagement.Application.Notifications;

public interface ISentNotifications
{
    IReadOnlyList<SentNotification> Recent(int count);
}

public sealed record SentNotification(DateTimeOffset SentAt, string To, string Subject, string Body, string Trigger);
