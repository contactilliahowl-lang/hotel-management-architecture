using HotelManagement.Application.Reservations;
using HotelManagement.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Reservations;

public sealed class RoomRepository(ReservationsDbContext db) : IRoomRepository
{
    public async Task<IReadOnlyList<Room>> GetAll(CancellationToken ct) =>
        (await db.Rooms.Include(r => r.Bookings).AsNoTracking().ToListAsync(ct))
            .OrderBy(r => r.Number.Value).ToList();

    public Task<Room?> GetById(Guid id, CancellationToken ct) =>
        db.Rooms.Include(r => r.Bookings).SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> ExistsWithNumber(RoomNumber number, CancellationToken ct) =>
        db.Rooms.AnyAsync(r => r.Number == number, ct);

    public void Add(Room room) => db.Rooms.Add(room);
}
