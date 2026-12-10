using HotelManagement.Application.Common.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
namespace HotelManagement.Infrastructure.Events;

/// <summary>
/// Шина подій у межах процесу: знаходить у DI-контейнері ВСІ обробники типу події і викликає їх.
/// Збій одного споживача логується й не зупиняє інших та не скасовує вже збережену зміну ініціатора.
/// Для гарантованої доставки між сервісами її можна замінити брокером (RabbitMQ, Kafka) + Outbox,
/// не змінюючи ні ініціаторів, ні обробників.
/// </summary>
public sealed class InProcessEventBus(IServiceProvider services, ILogger<InProcessEventBus> logger) : IEventBus
{
    public async Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class
    {
        // Обробники шукаємо за фактичним типом події: агрегат віддає події як IDomainEvent.
        var eventType = evt.GetType();
        var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);
        var handle = handlerType.GetMethod(nameof(IEventHandler<object>.HandleAsync))!;
        var handlers = services.GetServices(handlerType).OfType<object>().ToArray();
        logger.LogInformation("Event {Event}: {Count} handler(s)", eventType.Name, handlers.Length);

        foreach (var handler in handlers)
        {
            try
            {
                await (Task)handle.Invoke(handler, [evt, ct])!;
                logger.LogInformation("  {Handler} handled {Event}", handler.GetType().Name, eventType.Name);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var error = (ex as System.Reflection.TargetInvocationException)?.InnerException ?? ex;
                logger.LogError(error, "  {Handler} failed to handle {Event}", handler.GetType().Name, eventType.Name);
            }
        }
    }
}
