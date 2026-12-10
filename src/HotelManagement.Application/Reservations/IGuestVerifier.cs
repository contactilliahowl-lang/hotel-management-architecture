namespace HotelManagement.Application.Reservations;

public interface IGuestVerifier
{
    Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct);
}
