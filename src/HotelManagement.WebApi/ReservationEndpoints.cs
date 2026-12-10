using HotelManagement.Application.Reservations;
namespace HotelManagement.WebApi;

/// <summary>
/// HTTP-адаптер контексту Reservations. Бізнес-правил тут немає - лише делегування.
/// Кожен маршрут залежить лише від того сервісу, який йому потрібен (SRP, ISP).
/// </summary>
public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms").WithTags("Reservations");
        rooms.MapGet("/", (RoomCatalogService s, CancellationToken ct) => s.ListRooms(ct));
        rooms.MapGet("/{id:guid}", (Guid id, RoomCatalogService s, CancellationToken ct) => s.GetRoom(id, ct));
        rooms.MapGet("/available", (DateOnly checkIn, DateOnly checkOut, int? guests, RoomAvailabilityService s,
            CancellationToken ct) => s.FindAvailable(checkIn, checkOut, guests ?? 1, ct));
        rooms.MapPost("/", async (AddRoomRequest r, RoomCatalogService s, CancellationToken ct) =>
        {
            var room = await s.AddRoom(r.Number, r.Type, r.Capacity, r.PricePerNight, ct);
            return Results.Created($"/rooms/{room.Id}", room);
        });
        rooms.MapPost("/{id:guid}/bookings", async (Guid id, BookRoomRequest r, BookingService s,
            CancellationToken ct) =>
        {
            var confirmation = await s.Book(id, r.GuestId, r.CheckIn, r.CheckOut, r.GuestsCount, ct);
            return Results.Created($"/rooms/{id}", confirmation);
        });
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/cancel", (Guid id, Guid bookingId,
            BookingService s, CancellationToken ct) => s.CancelBooking(id, bookingId, ct));
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/move", (Guid id, Guid bookingId, MoveBookingRequest r,
            BookingService s, CancellationToken ct) => s.MoveBooking(id, bookingId, r.TargetRoomId, ct));
    }
}

public sealed record AddRoomRequest(string? Number, string? Type, int Capacity, decimal PricePerNight);
public sealed record BookRoomRequest(Guid GuestId, DateOnly CheckIn, DateOnly CheckOut, int GuestsCount);
public sealed record MoveBookingRequest(Guid TargetRoomId);
