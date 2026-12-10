namespace HotelManagement.Application.Common.Events;

/// <summary>Обробник однієї події: один клас - одна реакція системи на факт.</summary>
public interface IEventHandler<in TEvent> where TEvent : class
{
    Task HandleAsync(TEvent evt, CancellationToken ct);
}
