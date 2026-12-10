using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Guests.Events;
namespace HotelManagement.Application.Notifications;

/// <summary>Реакція на реєстрацію гостя: вітальний лист.</summary>
public sealed class SendWelcomeMessage(INotificationSender sender) : IEventHandler<GuestRegistered>
{
    public Task HandleAsync(GuestRegistered evt, CancellationToken ct) =>
        sender.Send(new NotificationMessage(evt.Email, "Ласкаво просимо!",
            $"{evt.FullName}, вас зареєстровано в системі готелю.", nameof(GuestRegistered)), ct);
}
