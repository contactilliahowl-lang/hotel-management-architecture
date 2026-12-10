using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

public sealed class BookingService(IRoomRepository rooms, IReservationsUnitOfWork unitOfWork, IGuestVerifier guests,
    IEventBus events, IRoomMapper mapper, TimeProvider clock)
{
    public async Task<BookingConfirmationDto> Book(Guid roomId, BookRoomCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var guestName = await guests.GetBookableGuestName(command.GuestId, ct)
            ?? throw new ApplicationRuleException("Гостя не зареєстровано в реєстрі гостей.");
        var room = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        var booking = room.Book(command.GuestId, new StayPeriod(command.CheckIn, command.CheckOut), command.GuestsCount,
            clock.Today());
        await unitOfWork.Commit(ct);
        await events.PublishDomainEventsAsync(room, ct);
        return mapper.ToConfirmation(room, booking, guestName);
    }

    public async Task<BookingCancelledDto> CancelBooking(Guid roomId, Guid bookingId, CancellationToken ct = default)
    {
        var room = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        room.CancelBooking(bookingId, clock.Today());
        var booking = room.Bookings.Single(b => b.Id == bookingId);
        await unitOfWork.Commit(ct);
        await events.PublishDomainEventsAsync(room, ct);
        return mapper.ToCancelled(room, booking);
    }

    public async Task<BookingMovedDto> MoveBooking(Guid roomId, Guid bookingId, MoveBookingCommand command,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var targetRoomId = command.TargetRoomId;
        if (roomId == targetRoomId)
            throw new ApplicationRuleException("Бронювання вже належить цій кімнаті.");
        var source = await rooms.GetById(roomId, ct) ?? throw new RoomNotFoundException();
        var target = await rooms.GetById(targetRoomId, ct) ?? throw new RoomNotFoundException();
        var current = source.Bookings.SingleOrDefault(b => b.Id == bookingId)
            ?? throw new DomainRuleException("Бронювання не належить цій кімнаті.");

        var today = clock.Today();
        source.CancelBooking(bookingId, today);
        var moved = target.Book(current.GuestId, current.Period, current.GuestsCount, today);
        // обидві кімнати зберігаються однією транзакцією
        await unitOfWork.Commit(ct);

        await events.PublishDomainEventsAsync(source, ct);
        await events.PublishDomainEventsAsync(target, ct);
        var guestName = await guests.GetBookableGuestName(current.GuestId, ct) ?? "";
        return mapper.ToMoved(source, target, moved, guestName);
    }
}
