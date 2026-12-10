namespace HotelManagement.Application.Common;

/// <summary>Фіксує всі зміни сценарію однією операцією. Реалізація - в Infrastructure.</summary>
public interface IUnitOfWork
{
    Task Save(CancellationToken ct);
}
