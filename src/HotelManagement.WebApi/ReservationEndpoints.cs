using HotelManagement.Application.Reservations;
namespace HotelManagement.WebApi;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms").WithTags("Reservations");
        rooms.MapGet("/", (RoomCatalogService s, CancellationToken ct) => s.ListRooms(ct));
        rooms.MapGet("/{id:guid}", (Guid id, RoomCatalogService s, CancellationToken ct) => s.GetRoom(id, ct));
        rooms.MapGet("/available", ([AsParameters] FindAvailableRoomsQuery query, RoomAvailabilityService s,
            CancellationToken ct) => s.FindAvailable(query, ct)).ProducesValidationProblem();
        rooms.MapPost("/", async (AddRoomCommand command, RoomCatalogService s, CancellationToken ct) =>
        {
            var room = await s.AddRoom(command, ct);
            return TypedResults.Created($"/rooms/{room.Id}", room);
        }).ProducesValidationProblem();
        rooms.MapPost("/{id:guid}/bookings", async (Guid id, BookRoomCommand command, BookingService s,
            CancellationToken ct) =>
        {
            var confirmation = await s.Book(id, command, ct);
            return TypedResults.Created($"/rooms/{id}", confirmation);
        }).ProducesValidationProblem();
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/cancel", (Guid id, Guid bookingId,
            BookingService s, CancellationToken ct) => s.CancelBooking(id, bookingId, ct));
        rooms.MapPost("/{id:guid}/bookings/{bookingId:guid}/move", (Guid id, Guid bookingId, MoveBookingCommand command,
            BookingService s, CancellationToken ct) => s.MoveBooking(id, bookingId, command, ct)).ProducesValidationProblem();
    }
}
