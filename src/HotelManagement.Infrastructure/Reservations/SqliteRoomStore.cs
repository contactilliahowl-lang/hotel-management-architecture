using HotelManagement.Application.Common;
using HotelManagement.Application.Reservations;
using HotelManagement.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Reservations;

public sealed class SqliteRoomStore(ReservationsDbContext db) : IRoomStore
{
    public async Task<IReadOnlyList<Room>> List(CancellationToken ct) =>
        (await db.Rooms.Include(r => r.Bookings).AsNoTracking().ToListAsync(ct))
            .OrderBy(r => r.Number.Value).ToList();

    // Агрегат завантажується повністю: Room перевіряє перетини дат з усіма бронюваннями.
    public Task<Room?> Find(Guid id, CancellationToken ct) =>
        db.Rooms.Include(r => r.Bookings).SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> NumberTaken(RoomNumber number, CancellationToken ct) =>
        db.Rooms.AnyAsync(r => r.Number == number, ct);

    public Task Add(Room room, CancellationToken ct)
    {
        db.Rooms.Add(room);
        return Task.CompletedTask;
    }

    public async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        { throw new ConflictException("Кімната одночасно змінилася. Оновіть дані та повторіть запит."); }
    }
}
