namespace HotelManagement.Application.Reservations;

// DTO контексту Reservations. Лише дані, без поведінки: доменні Room і Booking не виходять за межі
// прикладного шару. Окремий DTO на кожну операцію - зміна однієї з них не зачіпає інші.

// ---------- Вхідні DTO (команди та запити) ----------

public sealed record AddRoomCommand(string? Number, string? Type, int Capacity, decimal PricePerNight);

public sealed record BookRoomCommand(Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int GuestsCount);

public sealed record MoveBookingCommand(Guid TargetRoomId);

/// <summary>Параметри пошуку вільних кімнат (рядок запиту GET /rooms/available).</summary>
public sealed record FindAvailableRoomsQuery(DateOnly CheckIn, DateOnly CheckOut, int? Guests);

// ---------- Вихідні DTO ----------

/// <summary>Рядок публічного списку кімнат: без бронювань і ідентифікаторів гостей.</summary>
public sealed record RoomListItemDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    string Currency, int ActiveBookings);

/// <summary>Картка кімнати для адміністратора: разом з її бронюваннями.</summary>
public sealed record RoomDetailsDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    string Currency, BookingDto[] Bookings);

public sealed record BookingDto(Guid Id, Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int Nights,
    int GuestsCount, decimal TotalPrice, string Currency, string Status);

public sealed record AvailableRoomDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    decimal TotalPrice, string Currency);

/// <summary>Результат бронювання - поєднує дані двох контекстів, не змішуючи їхні моделі.</summary>
public sealed record BookingConfirmationDto(Guid RoomId, string RoomNumber, string GuestName, BookingDto Booking);

/// <summary>Результат перенесення: звідки і куди перенесено, нове бронювання.</summary>
public sealed record BookingMovedDto(string FromRoomNumber, Guid ToRoomId, string ToRoomNumber, string GuestName,
    BookingDto Booking);

/// <summary>Результат скасування: лише скасоване бронювання, а не вся кімната з чужими бронюваннями.</summary>
public sealed record BookingCancelledDto(Guid BookingId, Guid RoomId, string RoomNumber, DateOnly CheckIn,
    DateOnly CheckOut, string Status);
