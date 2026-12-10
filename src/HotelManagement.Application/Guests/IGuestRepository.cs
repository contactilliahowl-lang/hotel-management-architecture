using HotelManagement.Application.Common;
using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

public interface IGuestRepository
{
    Task<IReadOnlyList<Guest>> GetAll(CancellationToken ct);
    Task<Guest?> GetById(Guid id, CancellationToken ct);
    Task<bool> ExistsWithEmail(Email email, Guid? exceptGuestId, CancellationToken ct);
    void Add(Guest guest);
}

public interface IGuestRegistryUnitOfWork : IUnitOfWork { }
