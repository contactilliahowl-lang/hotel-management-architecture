namespace HotelManagement.Application.Notifications;

/// <summary>Журнал відправлених повідомлень - для перегляду через API.</summary>
public interface ISentNotifications
{
    IReadOnlyList<SentNotification> Recent(int count);
}

public sealed record SentNotification(DateTimeOffset SentAt, string To, string Subject, string Body, string Trigger);
