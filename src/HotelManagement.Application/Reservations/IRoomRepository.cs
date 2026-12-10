using HotelManagement.Application.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// Repository агрегату Room: прикладний шар працює з кімнатами як з колекцією.
/// Повертає доменні об'єкти (без IQueryable і типів ORM), не містить бізнес-логіки і нічого не зберігає.
/// </summary>
public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAll(CancellationToken ct);
    Task<Room?> GetById(Guid id, CancellationToken ct);
    Task<bool> ExistsWithNumber(RoomNumber number, CancellationToken ct);
    void Add(Room room);
}

/// <summary>Unit of Work контексту Reservations: усі зміни кімнат і бронювань однієї операції.</summary>
public interface IReservationsUnitOfWork : IUnitOfWork { }
