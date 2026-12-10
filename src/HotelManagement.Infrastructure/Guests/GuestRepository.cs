using HotelManagement.Application.Guests;
using HotelManagement.Domain.Guests;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Guests;

public sealed class GuestRepository(GuestsDbContext db) : IGuestRepository
{
    public async Task<IReadOnlyList<Guest>> GetAll(CancellationToken ct) =>
        await db.Guests.AsNoTracking().OrderBy(g => g.Email).ToListAsync(ct);

    public Task<Guest?> GetById(Guid id, CancellationToken ct) =>
        db.Guests.SingleOrDefaultAsync(g => g.Id == id, ct);

    public Task<bool> ExistsWithEmail(Email email, Guid? exceptGuestId, CancellationToken ct) =>
        db.Guests.AnyAsync(g => g.Email == email && g.Id != exceptGuestId, ct);

    public void Add(Guest guest) => db.Guests.Add(guest);
}
