using HotelManagement.Application.Common.Events;
using Microsoft.Extensions.Logging;
namespace HotelManagement.Infrastructure.Events;

/// <summary>Доставляє події одного типу всім його обробникам.</summary>
public interface IEventDispatcher
{
    bool CanDispatch(object evt);
    Task Dispatch(object evt, CancellationToken ct);
}

/// <summary>
/// Обробники TEvent приходять через конструктор (IEnumerable - усі зареєстровані реалізації),
/// тому ні диспетчер, ні шина не звертаються до контейнера самі (без service locator).
/// Збій одного обробника логується й не зупиняє інших.
/// </summary>
public sealed class EventDispatcher<TEvent>(IEnumerable<IEventHandler<TEvent>> handlers,
    ILogger<EventDispatcher<TEvent>> logger) : IEventDispatcher where TEvent : class
{
    public bool CanDispatch(object evt) => evt.GetType() == typeof(TEvent);

    public async Task Dispatch(object evt, CancellationToken ct)
    {
        var typed = (TEvent)evt;
        var all = handlers.ToArray();
        logger.LogInformation("Event {Event}: {Count} handler(s)", typeof(TEvent).Name, all.Length);
        foreach (var handler in all)
        {
            try
            {
                await handler.HandleAsync(typed, ct);
                logger.LogInformation("  {Handler} handled {Event}", handler.GetType().Name, typeof(TEvent).Name);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "  {Handler} failed to handle {Event}", handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
