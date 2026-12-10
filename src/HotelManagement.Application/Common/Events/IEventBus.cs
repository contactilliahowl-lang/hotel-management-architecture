namespace HotelManagement.Application.Common.Events;

public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class;
}
