using HotelManagement.Application.Notifications;
using Microsoft.Extensions.Logging;
namespace HotelManagement.Infrastructure.Notifications;

/// <summary>
/// Демонстраційний канал повідомлень: замість реального email "надсилає" в журнал у пам'яті та в лог.
/// Заміна на SMTP чи SMS-сервіс не торкнеться обробників подій - вони знають лише INotificationSender.
/// </summary>
public sealed class InMemoryNotificationChannel(TimeProvider clock, ILogger<InMemoryNotificationChannel> logger)
    : INotificationSender, ISentNotifications
{
    private const int Capacity = 100;
    private readonly Lock _gate = new();
    private readonly LinkedList<SentNotification> _sent = new();

    public Task Send(NotificationMessage message, CancellationToken ct)
    {
        var sent = new SentNotification(clock.GetUtcNow(), message.To, message.Subject, message.Body, message.Trigger);
        lock (_gate)
        {
            _sent.AddFirst(sent);
            if (_sent.Count > Capacity) _sent.RemoveLast();
        }
        logger.LogInformation("Notification to {To}: {Subject}", message.To, message.Subject);
        return Task.CompletedTask;
    }

    public IReadOnlyList<SentNotification> Recent(int count)
    {
        lock (_gate) return _sent.Take(Math.Clamp(count, 1, Capacity)).ToArray();
    }
}
