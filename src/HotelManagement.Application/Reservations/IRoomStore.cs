using HotelManagement.Application.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>Контракт збереження кімнат (агрегат Room разом із бронюваннями).</summary>
public interface IRoomStore : IUnitOfWork
{
    Task<IReadOnlyList<Room>> List(CancellationToken ct);
    Task<Room?> Find(Guid id, CancellationToken ct);
    Task<bool> NumberTaken(RoomNumber number, CancellationToken ct);
    Task Add(Room room, CancellationToken ct);
}
