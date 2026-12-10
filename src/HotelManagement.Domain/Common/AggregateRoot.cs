namespace HotelManagement.Domain.Common;

/// <summary>
/// Корінь агрегату: накопичує доменні події, що виникли під час виконання його методів.
/// Агрегат лише фіксує факт, а публікує події прикладний шар - після успішного збереження.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>Повертає накопичені події та очищує список, щоб кожна подія була опублікована один раз.</summary>
    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }
}
