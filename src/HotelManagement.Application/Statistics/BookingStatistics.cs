namespace HotelManagement.Application.Statistics;

/// <summary>
/// Проєкція (read model) для аналітики: будується лише з подій RoomBooked / BookingCancelled.
/// Reservations нічого не знає про її існування.
/// </summary>
public sealed class BookingStatistics
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, decimal> _revenue = [];
    private int _bookings, _cancellations, _nights;

    public void RecordBooking(int nights, decimal amount, string currency)
    {
        lock (_gate)
        {
            _bookings++;
            _nights += nights;
            _revenue[currency] = _revenue.GetValueOrDefault(currency) + amount;
        }
    }

    public void RecordCancellation(int nights, decimal amount, string currency)
    {
        lock (_gate)
        {
            _cancellations++;
            _nights -= nights;
            _revenue[currency] = _revenue.GetValueOrDefault(currency) - amount;
        }
    }

    public BookingStatisticsDto Snapshot()
    {
        lock (_gate)
            return new(_bookings, _cancellations, _bookings - _cancellations, _nights,
                new Dictionary<string, decimal>(_revenue));
    }
}

public sealed record BookingStatisticsDto(int Bookings, int Cancellations, int ActiveBookings, int BookedNights,
    IReadOnlyDictionary<string, decimal> Revenue);
