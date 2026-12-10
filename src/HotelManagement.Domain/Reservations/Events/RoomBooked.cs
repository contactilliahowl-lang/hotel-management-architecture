using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations.Events;

/// <summary>Кімнату заброньовано. Лише мінімальні дані про факт, без посилань на сутності.</summary>
public sealed record RoomBooked(
    Guid RoomId, string RoomNumber, Guid BookingId, Guid GuestId,
    DateOnly CheckIn, DateOnly CheckOut, int Nights, decimal TotalPrice, string Currency) : IDomainEvent;
