using HotelManagement.Application.Common;
using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

/// <summary>Контракт збереження гостей. Належить Application, реалізується в Infrastructure.</summary>
public interface IGuestStore : IUnitOfWork
{
    Task<IReadOnlyList<Guest>> List(CancellationToken ct);
    Task<Guest?> Find(Guid id, CancellationToken ct);
    Task<bool> EmailTaken(Email email, Guid? exceptGuestId, CancellationToken ct);
    Task Add(Guest guest, CancellationToken ct);
}
