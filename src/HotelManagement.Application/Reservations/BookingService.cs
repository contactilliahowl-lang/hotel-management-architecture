using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// SRP: життєвий цикл бронювання - створення і скасування.
/// Сценарій: завантажити агрегат > виконати доменну дію > зберегти > опублікувати події.
/// DIP + DI: усі залежності - абстракції, передані через конструктор (сховище, порт до Guest Registry,
/// шина подій, мапер, джерело часу). Клас не створює жодної залежності сам.
/// </summary>
public sealed class BookingService(IRoomStore store, IGuestVerifier guests, IEventBus events, IRoomMapper mapper,
    TimeProvider clock)
{
    public async Task<BookingConfirmationDto> Book(Guid roomId, Guid guestId, DateOnly checkIn, DateOnly checkOut,
        int guestsCount, CancellationToken ct = default)
    {
        // Взаємодія з іншим bounded context - лише через порт IGuestVerifier.
        var guestName = await guests.GetBookableGuestName(guestId, ct)
            ?? throw new ApplicationRuleException("Гостя не зареєстровано в реєстрі гостей.");
        var room = await store.Find(roomId, ct) ?? throw new RoomNotFoundException();
        var booking = room.Book(guestId, new StayPeriod(checkIn, checkOut), guestsCount, clock.Today());
        await store.Save(ct);
        await events.PublishDomainEventsAsync(room, ct); // RoomBooked
        return new BookingConfirmationDto(room.Id, room.Number.Value, guestName, mapper.ToDto(booking));
    }

    public async Task<RoomDto> CancelBooking(Guid roomId, Guid bookingId, CancellationToken ct = default)
    {
        var room = await store.Find(roomId, ct) ?? throw new RoomNotFoundException();
        room.CancelBooking(bookingId, clock.Today());
        await store.Save(ct);
        await events.PublishDomainEventsAsync(room, ct); // BookingCancelled
        return mapper.ToDto(room);
    }
}
