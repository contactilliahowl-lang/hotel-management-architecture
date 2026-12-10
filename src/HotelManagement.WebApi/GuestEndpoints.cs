using HotelManagement.Application.Guests;
namespace HotelManagement.WebApi;

/// <summary>HTTP-адаптер контексту Guest Registry: приймає і повертає лише DTO.</summary>
public static class GuestEndpoints
{
    public static void MapGuestEndpoints(this IEndpointRouteBuilder app)
    {
        var guests = app.MapGroup("/guests").WithTags("Guest Registry");
        guests.MapGet("/", (GuestService s, CancellationToken ct) => s.List(ct));
        guests.MapGet("/{id:guid}", (Guid id, GuestService s, CancellationToken ct) => s.Get(id, ct));
        guests.MapPost("/", async (RegisterGuestCommand command, GuestService s, CancellationToken ct) =>
        {
            var guest = await s.Register(command, ct);
            return TypedResults.Created($"/guests/{guest.Id}", guest);
        });
        guests.MapPut("/{id:guid}/contacts", (Guid id, UpdateGuestContactsCommand command, GuestService s,
            CancellationToken ct) => s.UpdateContacts(id, command, ct));
    }
}
