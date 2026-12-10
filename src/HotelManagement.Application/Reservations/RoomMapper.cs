using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>Перетворення агрегату Room на DTO контексту Reservations.</summary>
public interface IRoomMapper
{
    RoomDto ToDto(Room room);
    BookingDto ToDto(Booking booking);
    AvailableRoomDto ToAvailableDto(Room room, StayPeriod period);
}

/// <summary>
/// Легковаговий компонент без стану - реєструється як Transient.
/// Раніше це був статичний клас: його не можна було підмінити чи розширити без зміни сервісів.
/// </summary>
public sealed class RoomMapper : IRoomMapper
{
    public RoomDto ToDto(Room r) => new(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
        r.PricePerNight.Amount, r.PricePerNight.Currency,
        r.Bookings.OrderBy(b => b.Period.CheckIn).Select(ToDto).ToArray());

    public BookingDto ToDto(Booking b) => new(b.Id, b.GuestId, b.Period.CheckIn, b.Period.CheckOut,
        b.Period.Nights, b.GuestsCount, b.TotalPrice.Amount, b.TotalPrice.Currency, b.Status.ToString());

    public AvailableRoomDto ToAvailableDto(Room r, StayPeriod period) => new(r.Id, r.Number.Value,
        r.Type.ToString(), r.Capacity, r.PricePerNight.Amount, r.PricePerNight.Multiply(period.Nights).Amount,
        r.PricePerNight.Currency);
}
