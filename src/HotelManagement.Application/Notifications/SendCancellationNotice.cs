using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Domain.Reservations.Events;
namespace HotelManagement.Application.Notifications;

/// <summary>Реакція на скасування: повідомлення гостю.</summary>
public sealed class SendCancellationNotice(IGuestDirectory guests, INotificationSender sender)
    : IEventHandler<BookingCancelled>
{
    public async Task HandleAsync(BookingCancelled evt, CancellationToken ct)
    {
        var guest = await guests.FindSummary(evt.GuestId, ct);
        if (guest is null) return;
        await sender.Send(new NotificationMessage(guest.Email, $"Бронювання кімнати {evt.RoomNumber} скасовано",
            $"{guest.DisplayName}, ваше бронювання з {evt.CheckIn:yyyy-MM-dd} по {evt.CheckOut:yyyy-MM-dd} скасовано.",
            nameof(BookingCancelled)), ct);
    }
}
