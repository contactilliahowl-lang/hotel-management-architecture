namespace HotelManagement.Application.Common.Events;

public interface IEventHandler<in TEvent> where TEvent : class
{
    Task HandleAsync(TEvent evt, CancellationToken ct);
}
