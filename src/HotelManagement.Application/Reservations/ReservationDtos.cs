namespace HotelManagement.Application.Reservations;

public sealed record AddRoomCommand(string? Number, string? Type, int Capacity, decimal PricePerNight);

public sealed record BookRoomCommand(Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int GuestsCount) : IStayDates;

public sealed record MoveBookingCommand(Guid TargetRoomId);

public sealed record FindAvailableRoomsQuery(DateOnly CheckIn, DateOnly CheckOut, int? Guests) : IStayDates;

public sealed record RoomListItemDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    string Currency, int ActiveBookings);

public sealed record RoomDetailsDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    string Currency, BookingDto[] Bookings);

public sealed record BookingDto(Guid Id, Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int Nights,
    int GuestsCount, decimal TotalPrice, string Currency, string Status);

public sealed record AvailableRoomDto(Guid Id, string Number, string Type, int Capacity, decimal PricePerNight,
    decimal TotalPrice, string Currency);

public sealed record BookingConfirmationDto(Guid RoomId, string RoomNumber, string GuestName, BookingDto Booking);

public sealed record BookingMovedDto(string FromRoomNumber, Guid ToRoomId, string ToRoomNumber, string GuestName,
    BookingDto Booking);

public sealed record BookingCancelledDto(Guid BookingId, Guid RoomId, string RoomNumber, DateOnly CheckIn,
    DateOnly CheckOut, string Status);
