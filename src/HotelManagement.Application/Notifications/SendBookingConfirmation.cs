using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Domain.Reservations.Events;
namespace HotelManagement.Application.Notifications;

/// <summary>
/// Реакція на бронювання: підтвердження гостю. Контакти бере з опублікованого контракту
/// Guest Registry, тому подія RoomBooked не мусить переносити персональні дані.
/// </summary>
public sealed class SendBookingConfirmation(IGuestDirectory guests, INotificationSender sender)
    : IEventHandler<RoomBooked>
{
    public async Task HandleAsync(RoomBooked evt, CancellationToken ct)
    {
        var guest = await guests.FindSummary(evt.GuestId, ct);
        if (guest is null) return; // Немає кому надсилати - бронювання від цього не залежить.
        await sender.Send(new NotificationMessage(guest.Email, $"Бронювання кімнати {evt.RoomNumber} підтверджено",
            $"{guest.DisplayName}, чекаємо вас з {evt.CheckIn:yyyy-MM-dd} по {evt.CheckOut:yyyy-MM-dd} " +
            $"({evt.Nights} ноч.). До сплати: {evt.TotalPrice:0.##} {evt.Currency}.", nameof(RoomBooked)), ct);
    }
}
