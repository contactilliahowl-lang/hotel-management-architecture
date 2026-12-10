using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

public sealed class RoomAvailabilityService(IRoomRepository rooms, IRoomMapper mapper)
{
    public async Task<IReadOnlyList<AvailableRoomDto>> FindAvailable(FindAvailableRoomsQuery query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var period = new StayPeriod(query.CheckIn, query.CheckOut);
        var guestsCount = query.Guests ?? 1;
        return (await rooms.GetAll(ct))
            .Where(r => r.Capacity >= guestsCount && r.IsAvailable(period))
            .OrderBy(r => r.PricePerNight.Amount)
            .Select(r => mapper.ToAvailable(r, period))
            .ToArray();
    }
}
