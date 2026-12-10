using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Reservations.Events;
namespace HotelManagement.Application.Statistics;

/// <summary>Реакція на бронювання: оновити статистику (через абстракцію, не через конкретне сховище).</summary>
public sealed class CountBookingInStatistics(IBookingStatisticsWriter statistics) : IEventHandler<RoomBooked>
{
    public Task HandleAsync(RoomBooked evt, CancellationToken ct) =>
        statistics.RecordBooking(evt.Nights, evt.TotalPrice, evt.Currency, ct);
}

/// <summary>Реакція на скасування: відняти бронювання зі статистики.</summary>
public sealed class CountCancellationInStatistics(IBookingStatisticsWriter statistics) : IEventHandler<BookingCancelled>
{
    public Task HandleAsync(BookingCancelled evt, CancellationToken ct) =>
        statistics.RecordCancellation(evt.Nights, evt.TotalPrice, evt.Currency, ct);
}
