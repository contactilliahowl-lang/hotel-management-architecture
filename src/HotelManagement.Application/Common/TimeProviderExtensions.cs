namespace HotelManagement.Application.Common;

public static class TimeProviderExtensions
{
    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
