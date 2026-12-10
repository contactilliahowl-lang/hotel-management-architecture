using HotelManagement.Application.Common;
using HotelManagement.Application.Guests;
using HotelManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Guests;

/// <summary>Unit of Work модуля Guest Registry: власна БД модуля, дубль email > 409.</summary>
public sealed class GuestRegistryUnitOfWork(GuestsDbContext db)
    : EfUnitOfWork<GuestsDbContext>(db), IGuestRegistryUnitOfWork
{
    protected override Exception? Translate(DbUpdateException ex) =>
        ex.InnerException?.Message.Contains("UNIQUE") == true
            ? new ConflictException("Гість із такою електронною поштою вже зареєстрований.")
            : null;
}
