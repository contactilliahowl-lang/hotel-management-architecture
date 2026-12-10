using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations.Events;

public sealed record BookingCancelled(
    Guid RoomId, string RoomNumber, Guid BookingId, Guid GuestId,
    DateOnly CheckIn, DateOnly CheckOut, int Nights, decimal TotalPrice, string Currency) : IDomainEvent;
