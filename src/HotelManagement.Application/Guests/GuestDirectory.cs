namespace HotelManagement.Application.Guests;

/// <summary>Реалізація опублікованого контракту поверх сховища гостей.</summary>
public sealed class GuestDirectory(IGuestRepository guests) : IGuestDirectory
{
    public async Task<GuestSummary?> FindSummary(Guid guestId, CancellationToken ct)
    {
        var guest = await guests.GetById(guestId, ct);
        return guest is null ? null : new GuestSummary(guest.Id, guest.Name.ToString(), guest.Email.Value);
    }
}
