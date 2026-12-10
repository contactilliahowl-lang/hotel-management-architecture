using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

// DTO контексту Guest Registry: доменний Guest (з Value Objects FullName, Email) назовні не передається.

public sealed record RegisterGuestCommand(string? FirstName, string? LastName, string? Email, string? Phone);

public sealed record UpdateGuestContactsCommand(string? Email, string? Phone);

/// <summary>Рядок списку гостей: без телефону - список бачить більше людей, ніж картку гостя.</summary>
public sealed record GuestListItemDto(Guid Id, string FullName, string Email);

/// <summary>Картка гостя: повні контактні дані.</summary>
public sealed record GuestDetailsDto(Guid Id, string FirstName, string LastName, string Email, string? Phone);

public interface IGuestMapper
{
    GuestListItemDto ToListItem(Guest guest);
    GuestDetailsDto ToDetails(Guest guest);
}

/// <summary>Мапінг Guest у DTO. Раніше - приватний статичний метод усередині GuestService.</summary>
public sealed class GuestMapper : IGuestMapper
{
    public GuestListItemDto ToListItem(Guest g) => new(g.Id, g.Name.ToString(), g.Email.Value);

    public GuestDetailsDto ToDetails(Guest g) =>
        new(g.Id, g.Name.FirstName, g.Name.LastName, g.Email.Value, g.Phone);
}
