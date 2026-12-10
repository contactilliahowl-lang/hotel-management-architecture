using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

public sealed record RegisterGuestCommand(string? FirstName, string? LastName, string? Email, string? Phone);

public sealed record UpdateGuestContactsCommand(string? Email, string? Phone);

public sealed record GuestListItemDto(Guid Id, string FullName, string Email);

public sealed record GuestDetailsDto(Guid Id, string FirstName, string LastName, string Email, string? Phone);

public interface IGuestMapper
{
    GuestListItemDto ToListItem(Guest guest);
    GuestDetailsDto ToDetails(Guest guest);
}

public sealed class GuestMapper : IGuestMapper
{
    public GuestListItemDto ToListItem(Guest g) => new(g.Id, g.Name.ToString(), g.Email.Value);

    public GuestDetailsDto ToDetails(Guest g) =>
        new(g.Id, g.Name.FirstName, g.Name.LastName, g.Email.Value, g.Phone);
}
