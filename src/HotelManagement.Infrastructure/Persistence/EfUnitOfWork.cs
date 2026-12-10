using HotelManagement.Application.Common;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Persistence;

public abstract class EfUnitOfWork<TContext>(TContext db) : IUnitOfWork where TContext : DbContext
{
    public async Task Commit(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (Translate(ex) is { } error)
        {
            // транзакцію відкочено, тому скидаємо і незбережені зміни
            db.ChangeTracker.Clear();
            throw error;
        }
    }

    protected abstract Exception? Translate(DbUpdateException ex);
}
