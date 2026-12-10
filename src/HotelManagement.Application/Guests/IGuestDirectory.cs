namespace HotelManagement.Application.Guests;

public interface IGuestDirectory
{
    Task<GuestSummary?> FindSummary(Guid guestId, CancellationToken ct);
}

public sealed record GuestSummary(Guid GuestId, string DisplayName, string Email);
