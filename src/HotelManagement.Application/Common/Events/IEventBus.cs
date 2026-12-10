namespace HotelManagement.Application.Common.Events;

/// <summary>
/// Канал доставки подій. Ініціатор (producer) знає лише цю абстракцію,
/// а не те, скільки обробників (consumer) є і що саме вони роблять.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class;
}
