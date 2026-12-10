using HotelManagement.Application.Statistics;
namespace HotelManagement.Infrastructure.Statistics;

/// <summary>
/// Деталь реалізації: статистика в пам'яті процесу (потокобезпечно).
/// Реалізує обидва вузькі контракти; заміна на БД або Redis не зачепить Application.
/// </summary>
public sealed class InMemoryBookingStatistics : IBookingStatisticsWriter, IBookingStatisticsReader
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, decimal> _revenue = [];
    private int _bookings, _cancellations, _nights;

    public Task RecordBooking(int nights, decimal amount, string currency, CancellationToken ct)
    {
        lock (_gate)
        {
            _bookings++;
            _nights += nights;
            _revenue[currency] = _revenue.GetValueOrDefault(currency) + amount;
        }
        return Task.CompletedTask;
    }

    public Task RecordCancellation(int nights, decimal amount, string currency, CancellationToken ct)
    {
        lock (_gate)
        {
            _cancellations++;
            _nights -= nights;
            _revenue[currency] = _revenue.GetValueOrDefault(currency) - amount;
        }
        return Task.CompletedTask;
    }

    public Task<BookingStatisticsDto> GetSnapshot(CancellationToken ct)
    {
        lock (_gate)
            return Task.FromResult(new BookingStatisticsDto(_bookings, _cancellations, _bookings - _cancellations,
                _nights, new Dictionary<string, decimal>(_revenue)));
    }
}
