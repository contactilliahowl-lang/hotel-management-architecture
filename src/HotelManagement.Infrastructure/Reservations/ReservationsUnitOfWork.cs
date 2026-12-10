using HotelManagement.Application.Common;
using HotelManagement.Application.Reservations;
using HotelManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Reservations;

/// <summary>Unit of Work модуля Reservations: власна БД модуля, конфлікт версій > 409.</summary>
public sealed class ReservationsUnitOfWork(ReservationsDbContext db)
    : EfUnitOfWork<ReservationsDbContext>(db), IReservationsUnitOfWork
{
    protected override Exception? Translate(DbUpdateException ex) => ex is DbUpdateConcurrencyException
        ? new ConflictException("Кімната одночасно змінилася. Оновіть дані та повторіть запит.")
        : null;
}
