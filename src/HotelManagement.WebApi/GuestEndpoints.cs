using HotelManagement.Application.Guests;
namespace HotelManagement.WebApi;

/// <summary>HTTP-адаптер контексту Guest Registry: лише перетворює запит на виклик сценарію.</summary>
public static class GuestEndpoints
{
    public static void MapGuestEndpoints(this IEndpointRouteBuilder app)
    {
        var guests = app.MapGroup("/guests").WithTags("Guest Registry");
        guests.MapGet("/", (GuestService s, CancellationToken ct) => s.List(ct));
        guests.MapGet("/{id:guid}", (Guid id, GuestService s, CancellationToken ct) => s.Get(id, ct));
        guests.MapPost("/", async (RegisterGuestRequest r, GuestService s, CancellationToken ct) =>
        {
            var guest = await s.Register(r.FirstName, r.LastName, r.Email, r.Phone, ct);
            return Results.Created($"/guests/{guest.Id}", guest);
        });
        guests.MapPut("/{id:guid}/contacts", (Guid id, UpdateContactsRequest r, GuestService s, CancellationToken ct) =>
            s.UpdateContacts(id, r.Email, r.Phone, ct));
    }
}

public sealed record RegisterGuestRequest(string? FirstName, string? LastName, string? Email, string? Phone);
public sealed record UpdateContactsRequest(string? Email, string? Phone);
