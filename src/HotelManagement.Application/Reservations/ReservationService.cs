using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

public sealed class RoomNotFoundException() : NotFoundException("Кімнату не знайдено.");

/// <summary>
/// Сценарії контексту Reservations: завантажити агрегат > виконати доменну дію > зберегти > опублікувати події.
/// Бізнес-правила тут не дублюються - їх перевіряє Room. Хто реагує на події, сервіс не знає.
/// </summary>
public sealed class ReservationService(IRoomStore store, IGuestVerifier guests, IEventBus events, TimeProvider clock)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<RoomDto>> ListRooms(CancellationToken ct = default) =>
        (await store.List(ct)).Select(ToDto).ToArray();

    public async Task<RoomDto> GetRoom(Guid id, CancellationToken ct = default) =>
        ToDto(await store.Find(id, ct) ?? throw new RoomNotFoundException());

    public async Task<RoomDto> AddRoom(string? number, string? type, int capacity, decimal pricePerNight,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<RoomType>(type, ignoreCase: true, out var roomType) || !Enum.IsDefined(roomType))
            throw new DomainRuleException($"Тип кімнати має бути одним із: {string.Join(", ", Enum.GetNames<RoomType>())}.");
        var room = new Room(new RoomNumber(number), roomType, capacity, new Money(pricePerNight));
        if (await store.NumberTaken(room.Number, ct))
            throw new ConflictException($"Кімната з номером {room.Number} вже існує.");
        await store.Add(room, ct);
        await store.Save(ct);
        return ToDto(room);
    }

    public async Task<IReadOnlyList<AvailableRoomDto>> FindAvailable(DateOnly checkIn, DateOnly checkOut, int guestsCount,
        CancellationToken ct = default)
    {
        var period = new StayPeriod(checkIn, checkOut);
        return (await store.List(ct))
            .Where(r => r.Capacity >= guestsCount && r.IsAvailable(period))
            .OrderBy(r => r.PricePerNight.Amount)
            .Select(r => new AvailableRoomDto(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
                r.PricePerNight.Amount, r.PricePerNight.Multiply(period.Nights).Amount, r.PricePerNight.Currency))
            .ToArray();
    }

    public async Task<BookingConfirmationDto> Book(Guid roomId, Guid guestId, DateOnly checkIn, DateOnly checkOut,
        int guestsCount, CancellationToken ct = default)
    {
        // Взаємодія з іншим bounded context - лише через порт IGuestVerifier.
        var guestName = await guests.GetBookableGuestName(guestId, ct)
            ?? throw new ApplicationRuleException("Гостя не зареєстровано в реєстрі гостей.");
        var room = await store.Find(roomId, ct) ?? throw new RoomNotFoundException();
        var booking = room.Book(guestId, new StayPeriod(checkIn, checkOut), guestsCount, Today);
        await store.Save(ct);
        await events.PublishDomainEventsAsync(room, ct); // RoomBooked
        return new BookingConfirmationDto(room.Id, room.Number.Value, guestName, ToDto(booking));
    }

    public async Task<RoomDto> CancelBooking(Guid roomId, Guid bookingId, CancellationToken ct = default)
    {
        var room = await store.Find(roomId, ct) ?? throw new RoomNotFoundException();
        room.CancelBooking(bookingId, Today);
        await store.Save(ct);
        await events.PublishDomainEventsAsync(room, ct); // BookingCancelled
        return ToDto(room);
    }

    private static RoomDto ToDto(Room r) => new(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
        r.PricePerNight.Amount, r.PricePerNight.Currency,
        r.Bookings.OrderBy(b => b.Period.CheckIn).Select(ToDto).ToArray());

    private static BookingDto ToDto(Booking b) => new(b.Id, b.GuestId, b.Period.CheckIn, b.Period.CheckOut,
        b.Period.Nights, b.GuestsCount, b.TotalPrice.Amount, b.TotalPrice.Currency, b.Status.ToString());
}
