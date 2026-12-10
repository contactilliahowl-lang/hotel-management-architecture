using HotelManagement.Application.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetAll(CancellationToken ct);
    Task<Room?> GetById(Guid id, CancellationToken ct);
    Task<bool> ExistsWithNumber(RoomNumber number, CancellationToken ct);
    void Add(Room room);
}

public interface IReservationsUnitOfWork : IUnitOfWork { }
