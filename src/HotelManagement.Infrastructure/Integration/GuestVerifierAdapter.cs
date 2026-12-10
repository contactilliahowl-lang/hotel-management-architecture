using HotelManagement.Application.Guests;
using HotelManagement.Application.Reservations;
namespace HotelManagement.Infrastructure.Integration;

public sealed class GuestVerifierAdapter(IGuestDirectory directory) : IGuestVerifier
{
    public async Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct) =>
        (await directory.FindSummary(guestId, ct))?.DisplayName;
}
