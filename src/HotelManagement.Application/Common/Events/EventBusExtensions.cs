using HotelManagement.Domain.Common;
namespace HotelManagement.Application.Common.Events;

public static class EventBusExtensions
{
    /// <summary>
    /// Публікує події агрегату. Викликається ПІСЛЯ успішного збереження: якщо зміну відхилено
    /// (помилка правила, конфлікт версій), споживачі не дізнаються про факт, якого не було.
    /// </summary>
    public static async Task PublishDomainEventsAsync(this IEventBus bus, AggregateRoot aggregate, CancellationToken ct)
    {
        foreach (var domainEvent in aggregate.DequeueDomainEvents())
            await bus.PublishAsync(domainEvent, ct);
    }
}
