using HotelManagement.Application.Reservations;
namespace HotelManagement.WebApi;

/// <summary>
/// HTTP-адаптер контексту Reservations. Бізнес-правил тут немає - лише делегування.
/// Приймає вхідні DTO (команди) і повертає вихідні DTO: доменні об'єкти сюди не потрапляють.
/// TypedResults описують тип відповіді, тому Swagger показує схему кожного DTO.
/// </summary>
public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms").WithTags("Reservations");
        rooms.MapGet("/", (RoomCatalogService s, CancellationToken ct) => s.ListRooms(ct));
        rooms.MapGet("/{id:guid}", (Guid id, RoomCatalogService s, CancellationToken ct) => s.GetRoom(id, ct));
        rooms.MapGet("/available", ([AsParameters] FindAvailableRoomsQuery query, RoomAvailabilityService s,
            CancellationToken ct) => s.FindAvailable(query, ct));
        rooms.MapPost("/", async (AddRoomCommand command, RoomCatalogService s, CancellationToken ct) =>
        {
            var room = await s.AddRoom(command, ct);
            return TypedResults.Created($"/rooms/{room.Id}", room);
        });
        rooms.MapPost("/{id:guid}/bookings", async (Guid id, BookRoomCommand command, BookingService s,
            CancellationToken ct) =>
        {
            var confirmation = await s.Book(id, command, ct);
            return TypedResults.Created($"/rooms/{id}", confirmation);
        });
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/cancel", (Guid id, Guid bookingId,
            BookingService s, CancellationToken ct) => s.CancelBooking(id, bookingId, ct));
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/move", (Guid id, Guid bookingId, MoveBookingCommand command,
            BookingService s, CancellationToken ct) => s.MoveBooking(id, bookingId, command, ct));
    }
}
