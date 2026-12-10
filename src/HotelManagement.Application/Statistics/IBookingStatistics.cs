namespace HotelManagement.Application.Statistics;

public interface IBookingStatisticsWriter
{
    Task RecordBooking(int nights, decimal amount, string currency, CancellationToken ct);
    Task RecordCancellation(int nights, decimal amount, string currency, CancellationToken ct);
}

public interface IBookingStatisticsReader
{
    Task<BookingStatisticsDto> GetSnapshot(CancellationToken ct);
}

public sealed record BookingStatisticsDto(int Bookings, int Cancellations, int ActiveBookings, int BookedNights,
    IReadOnlyDictionary<string, decimal> Revenue);
