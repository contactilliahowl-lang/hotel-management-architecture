using HotelManagement.Application.Guests;
using HotelManagement.Application.Reservations;
namespace HotelManagement.Infrastructure.Integration;

/// <summary>
/// Anti-corruption layer між контекстами: перекладає опублікований контракт Guest Registry
/// (IGuestDirectory / GuestSummary) на порт Reservations (IGuestVerifier).
/// Якщо Guest Registry стане окремим мікросервісом, зміниться лише цей адаптер (напр., на HTTP-клієнт).
/// </summary>
public sealed class GuestVerifierAdapter(IGuestDirectory directory) : IGuestVerifier
{
    public async Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct) =>
        (await directory.FindSummary(guestId, ct))?.DisplayName;
}
