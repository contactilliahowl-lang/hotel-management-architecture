using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// SRP: пошук вільних кімнат на дати. Лише читає дані: не змінює стан і не публікує подій.
/// </summary>
public sealed class RoomAvailabilityService(IRoomRepository rooms, IRoomMapper mapper)
{
    public async Task<IReadOnlyList<AvailableRoomDto>> FindAvailable(DateOnly checkIn, DateOnly checkOut,
        int guestsCount, CancellationToken ct = default)
    {
        var period = new StayPeriod(checkIn, checkOut);
        return (await rooms.GetAll(ct))
            .Where(r => r.Capacity >= guestsCount && r.IsAvailable(period))
            .OrderBy(r => r.PricePerNight.Amount)
            .Select(r => mapper.ToAvailableDto(r, period))
            .ToArray();
    }
}
