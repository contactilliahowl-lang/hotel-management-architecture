using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// Мапінг доменної моделі контексту Reservations у DTO. Єдине місце, яке знає і домен, і формат відповіді:
/// сервіси викликають мапер, а API бачить лише DTO.
/// </summary>
public interface IRoomMapper
{
    RoomListItemDto ToListItem(Room room);
    RoomDetailsDto ToDetails(Room room);
    BookingDto ToDto(Booking booking);
    AvailableRoomDto ToAvailable(Room room, StayPeriod period);
    BookingConfirmationDto ToConfirmation(Room room, Booking booking, string guestName);
    BookingMovedDto ToMoved(Room from, Room to, Booking booking, string guestName);
    BookingCancelledDto ToCancelled(Room room, Booking booking);
}

/// <summary>Ручний мапінг: явний, без рефлексії; компонент без стану - реєструється як Transient.</summary>
public sealed class RoomMapper : IRoomMapper
{
    public RoomListItemDto ToListItem(Room r) => new(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
        r.PricePerNight.Amount, r.PricePerNight.Currency, r.Bookings.Count(b => b.IsActive));

    public RoomDetailsDto ToDetails(Room r) => new(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
        r.PricePerNight.Amount, r.PricePerNight.Currency,
        r.Bookings.OrderBy(b => b.Period.CheckIn).Select(ToDto).ToArray());

    public BookingDto ToDto(Booking b) => new(b.Id, b.GuestId, b.Period.CheckIn, b.Period.CheckOut,
        b.Period.Nights, b.GuestsCount, b.TotalPrice.Amount, b.TotalPrice.Currency, b.Status.ToString());

    public AvailableRoomDto ToAvailable(Room r, StayPeriod period) => new(r.Id, r.Number.Value,
        r.Type.ToString(), r.Capacity, r.PricePerNight.Amount, r.PricePerNight.Multiply(period.Nights).Amount,
        r.PricePerNight.Currency);

    public BookingConfirmationDto ToConfirmation(Room room, Booking booking, string guestName) =>
        new(room.Id, room.Number.Value, guestName, ToDto(booking));

    public BookingMovedDto ToMoved(Room from, Room to, Booking booking, string guestName) =>
        new(from.Number.Value, to.Id, to.Number.Value, guestName, ToDto(booking));

    public BookingCancelledDto ToCancelled(Room room, Booking b) =>
        new(b.Id, room.Id, room.Number.Value, b.Period.CheckIn, b.Period.CheckOut, b.Status.ToString());
}
