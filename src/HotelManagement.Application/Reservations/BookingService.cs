using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// SRP: життєвий цикл бронювання - створення, скасування, перенесення.
/// Сценарій: завантажити агрегати з репозиторію > виконати доменні дії > Commit (Unit of Work) > опублікувати події.
/// Клас працює лише з абстракціями: репозиторій, Unit of Work, порт до Guest Registry, шина подій, мапер, годинник.
/// </summary>
public sealed class BookingService(IRoomRepository rooms, IReservationsUnitOfWork unitOfWork, IGuestVerifier guests,
    IEventBus events, IRoomMapper mapper, TimeProvider clock)
{
    public async Task<BookingConfirmationDto> Book(Guid roomId, Guid guestId, DateOnly checkIn, DateOnly checkOut,
        int guestsCount, CancellationToken ct = default)
    {
        // Взаємодія з іншим bounded context - лише через порт IGuestVerifier.
        var guestName = await guests.GetBookableGuestName(guestId, ct)
            ?? throw new ApplicationRuleException("Гостя не зареєстровано в реєстрі гостей.");
        var room = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        var booking = room.Book(guestId, new StayPeriod(checkIn, checkOut), guestsCount, clock.Today());
        await unitOfWork.Commit(ct);
        await events.PublishDomainEventsAsync(room, ct); // RoomBooked
        return new BookingConfirmationDto(room.Id, room.Number.Value, guestName, mapper.ToDto(booking));
    }

    public async Task<RoomDto> CancelBooking(Guid roomId, Guid bookingId, CancellationToken ct = default)
    {
        var room = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        room.CancelBooking(bookingId, clock.Today());
        await unitOfWork.Commit(ct);
        await events.PublishDomainEventsAsync(room, ct); // BookingCancelled
        return mapper.ToDto(room);
    }

    /// <summary>
    /// Перенесення бронювання в іншу кімнату змінює ДВА агрегати: скасування в одній кімнаті і нове
    /// бронювання в іншій. Обидві зміни фіксуються одним Commit - гість не може залишитися ні з двома
    /// бронюваннями, ні без жодного. Події публікуються лише після успішного Commit.
    /// </summary>
    public async Task<BookingConfirmationDto> MoveBooking(Guid roomId, Guid bookingId, Guid targetRoomId,
        CancellationToken ct = default)
    {
        if (roomId == targetRoomId)
            throw new ApplicationRuleException("Бронювання вже належить цій кімнаті.");
        var source = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        var target = await rooms.GetById(targetRoomId, ct) ?? throw new RoomNotFoundException();
        var current = source.Bookings.SingleOrDefault(b => b.Id == bookingId)
            ?? throw new DomainRuleException("Бронювання не належить цій кімнаті.");

        var today = clock.Today();
        source.CancelBooking(bookingId, today);
        var moved = target.Book(current.GuestId, current.Period, current.GuestsCount, today);
        await unitOfWork.Commit(ct); // одна транзакція для обох кімнат

        await events.PublishDomainEventsAsync(source, ct); // BookingCancelled
        await events.PublishDomainEventsAsync(target, ct); // RoomBooked
        var guestName = await guests.GetBookableGuestName(current.GuestId, ct) ?? "";
        return new BookingConfirmationDto(target.Id, target.Number.Value, guestName, mapper.ToDto(moved));
    }
}
