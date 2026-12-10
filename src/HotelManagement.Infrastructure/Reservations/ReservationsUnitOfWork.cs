using HotelManagement.Application.Common;
using HotelManagement.Application.Reservations;
using HotelManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Reservations;

public sealed class ReservationsUnitOfWork(ReservationsDbContext db)
    : EfUnitOfWork<ReservationsDbContext>(db), IReservationsUnitOfWork
{
    protected override Exception? Translate(DbUpdateException ex) => ex is DbUpdateConcurrencyException
        ? new ConflictException("Кімната одночасно змінилася. Оновіть дані та повторіть запит.")
        : null;
}
