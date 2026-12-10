namespace HotelManagement.Application.Common;

/// <summary>
/// Unit of Work: фіксує всі зміни однієї бізнес-операції атомарно - або всі, або жодної.
/// Репозиторії лише додають і змінюють агрегати; зберігає їх тільки Unit of Work.
/// Інтерфейс належить Application, реалізація (EF Core) - Infrastructure.
/// </summary>
public interface IUnitOfWork
{
    Task Commit(CancellationToken ct);
}
