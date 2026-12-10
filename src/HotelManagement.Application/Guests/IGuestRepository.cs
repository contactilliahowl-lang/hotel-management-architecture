using HotelManagement.Application.Common;
using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

/// <summary>Repository агрегату Guest. Без бізнес-логіки і без збереження змін.</summary>
public interface IGuestRepository
{
    Task<IReadOnlyList<Guest>> GetAll(CancellationToken ct);
    Task<Guest?> GetById(Guid id, CancellationToken ct);
    Task<bool> ExistsWithEmail(Email email, Guid? exceptGuestId, CancellationToken ct);
    void Add(Guest guest);
}

/// <summary>
/// Unit of Work контексту Guest Registry. Окремий від Reservations, бо кожен bounded context
/// має власну базу даних: транзакція не виходить за межі контексту.
/// </summary>
public interface IGuestRegistryUnitOfWork : IUnitOfWork { }
