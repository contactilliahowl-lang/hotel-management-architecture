using HotelManagement.Application.Common;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Reservations;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Reservations;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Persistence;

/// <summary>
/// Unit of Work на EF Core. Репозиторії контексту отримують той самий Scoped DbContext, тому всі їхні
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

public sealed class ReservationsUnitOfWork(ReservationsDbContext db)
    : EfUnitOfWork<ReservationsDbContext>(db), IReservationsUnitOfWork
{
    protected override Exception? Translate(DbUpdateException ex) => ex is DbUpdateConcurrencyException
        ? new ConflictException("Кімната одночасно змінилася. Оновіть дані та повторіть запит.")
        : null;
}

public sealed class GuestRegistryUnitOfWork(GuestsDbContext db)
    : EfUnitOfWork<GuestsDbContext>(db), IGuestRegistryUnitOfWork
{
    protected override Exception? Translate(DbUpdateException ex) =>
        ex.InnerException?.Message.Contains("UNIQUE") == true
            ? new ConflictException("Гість із такою електронною поштою вже зареєстрований.")
            : null;
}
