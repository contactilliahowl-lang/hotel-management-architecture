using HotelManagement.Application.Common.Events;
namespace HotelManagement.Infrastructure.Events;

/// <summary>
/// Шина подій у межах процесу. Отримує диспетчери всіх типів подій через конструктор і передає подію тому,
/// що відповідає її фактичному типу (агрегат віддає події як IDomainEvent).
/// Раніше шина приймала IServiceProvider і сама шукала обробники в контейнері (service locator) через рефлексію.
/// Її можна замінити брокером (RabbitMQ, Kafka) + Outbox, не змінюючи ні ініціаторів, ні обробників.
/// </summary>
public sealed class InProcessEventBus(IEnumerable<IEventDispatcher> dispatchers) : IEventBus
{
    public async Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class
    {
        foreach (var dispatcher in dispatchers.Where(d => d.CanDispatch(evt)))
            await dispatcher.Dispatch(evt, ct);
    }
}
