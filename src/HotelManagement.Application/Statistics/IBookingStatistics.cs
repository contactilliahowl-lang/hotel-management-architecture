namespace HotelManagement.Application.Statistics;

/// <summary>
/// ISP: запис статистики потрібен лише обробникам подій...
/// DIP: ...а як і де вона зберігається, вирішує Infrastructure.
/// </summary>
public interface IBookingStatisticsWriter
{
    Task RecordBooking(int nights, decimal amount, string currency, CancellationToken ct);
    Task RecordCancellation(int nights, decimal amount, string currency, CancellationToken ct);
}

/// <summary>ISP: читання статистики потрібне лише API - без доступу до методів запису.</summary>
public interface IBookingStatisticsReader
{
    Task<BookingStatisticsDto> GetSnapshot(CancellationToken ct);
}

public sealed record BookingStatisticsDto(int Bookings, int Cancellations, int ActiveBookings, int BookedNights,
    IReadOnlyDictionary<string, decimal> Revenue);
