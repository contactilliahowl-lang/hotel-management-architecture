using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>Єдине місце перетворення агрегату Room на DTO контексту Reservations.</summary>
internal static class ReservationMapper
{
    public static RoomDto ToDto(this Room r) => new(r.Id, r.Number.Value, r.Type.ToString(), r.Capacity,
        r.PricePerNight.Amount, r.PricePerNight.Currency,
        r.Bookings.OrderBy(b => b.Period.CheckIn).Select(ToDto).ToArray());

    public static BookingDto ToDto(this Booking b) => new(b.Id, b.GuestId, b.Period.CheckIn, b.Period.CheckOut,
        b.Period.Nights, b.GuestsCount, b.TotalPrice.Amount, b.TotalPrice.Currency, b.Status.ToString());

    public static AvailableRoomDto ToAvailableDto(this Room r, StayPeriod period) => new(r.Id, r.Number.Value,
        r.Type.ToString(), r.Capacity, r.PricePerNight.Amount, r.PricePerNight.Multiply(period.Nights).Amount,
        r.PricePerNight.Currency);
}
