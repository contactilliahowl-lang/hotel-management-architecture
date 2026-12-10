using HotelManagement.Domain.Common;
namespace HotelManagement.Application.Common.Events;

public static class EventBusExtensions
{
    public static async Task PublishDomainEventsAsync(this IEventBus bus, AggregateRoot aggregate, CancellationToken ct)
    {
        foreach (var domainEvent in aggregate.DequeueDomainEvents())
            await bus.PublishAsync(domainEvent, ct);
    }
}
