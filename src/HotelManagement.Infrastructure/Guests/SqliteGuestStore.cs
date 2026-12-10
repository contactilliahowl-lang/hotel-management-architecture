using HotelManagement.Application.Common;
using HotelManagement.Application.Guests;
using HotelManagement.Domain.Guests;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Guests;

public sealed class SqliteGuestStore(GuestsDbContext db) : IGuestStore
{
    public async Task<IReadOnlyList<Guest>> List(CancellationToken ct) =>
        await db.Guests.AsNoTracking().OrderBy(g => g.Email).ToListAsync(ct);

    public Task<Guest?> Find(Guid id, CancellationToken ct) =>
        db.Guests.SingleOrDefaultAsync(g => g.Id == id, ct);

    public Task<bool> EmailTaken(Email email, Guid? exceptGuestId, CancellationToken ct) =>
        db.Guests.AnyAsync(g => g.Email == email && g.Id != exceptGuestId, ct);

    public Task Add(Guest guest, CancellationToken ct)
    {
        db.Guests.Add(guest);
        return Task.CompletedTask;
    }

    public async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE") == true)
        { throw new ConflictException("Гість із такою електронною поштою вже зареєстрований."); }
    }
}
