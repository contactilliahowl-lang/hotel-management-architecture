using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Reservations.Events;
namespace HotelManagement.Application.Statistics;

public sealed class CountBookingInStatistics(IBookingStatisticsWriter statistics) : IEventHandler<RoomBooked>
{
    public Task HandleAsync(RoomBooked evt, CancellationToken ct) =>
        statistics.RecordBooking(evt.Nights, evt.TotalPrice, evt.Currency, ct);
}

public sealed class CountCancellationInStatistics(IBookingStatisticsWriter statistics) : IEventHandler<BookingCancelled>
{
    public Task HandleAsync(BookingCancelled evt, CancellationToken ct) =>
        statistics.RecordCancellation(evt.Nights, evt.TotalPrice, evt.Currency, ct);
}
