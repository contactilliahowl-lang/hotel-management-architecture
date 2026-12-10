using HotelManagement.Application.Common;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Persistence;

/// <summary>
/// Спільна основа Unit of Work на EF Core (не належить жодному модулю). Конкретні UoW живуть у своїх модулях.
/// Репозиторії контексту отримують той самий Scoped DbContext, тому всі їхні
/// зміни в межах запиту накопичуються в одному ChangeTracker і фіксуються одним SaveChanges,
/// який EF Core виконує в одній транзакції: при будь-якій помилці БД відкочує всі зміни операції.
/// </summary>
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
            db.ChangeTracker.Clear(); // транзакцію відкочено - відкидаємо і незбережені зміни в пам'яті
            throw error;
        }
    }

    /// <summary>Перекладає помилку БД на помилку прикладного рівня, щоб деталі ORM не виходили назовні.</summary>
    protected abstract Exception? Translate(DbUpdateException ex);
}
