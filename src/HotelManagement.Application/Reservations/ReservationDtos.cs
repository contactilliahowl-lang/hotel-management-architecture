namespace HotelManagement.Application.Reservations;

public sealed record RoomDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    string Currency, BookingDto[] Bookings);

public sealed record BookingDto(Guid Id, Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int Nights,
    int GuestsCount, decimal TotalPrice, string Currency, string Status);

/// <summary>Підтвердження бронювання - поєднує дані двох контекстів, не змішуючи їхні моделі.</summary>
public sealed record BookingConfirmationDto(Guid RoomId, string RoomNumber, string GuestName, BookingDto Booking);

public sealed record AvailableRoomDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    decimal TotalPrice, string Currency);
