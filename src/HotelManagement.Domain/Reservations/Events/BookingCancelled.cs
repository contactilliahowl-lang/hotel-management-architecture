using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations.Events;

/// <summary>Бронювання скасовано - дати знову вільні.</summary>
public sealed record BookingCancelled(
    Guid RoomId, string RoomNumber, Guid BookingId, Guid GuestId,
    DateOnly CheckIn, DateOnly CheckOut, int Nights, decimal TotalPrice, string Currency) : IDomainEvent;
