namespace HotelManagement.Application.Common;

public static class TimeProviderExtensions
{
    /// <summary>Поточна дата готелю. Джерело часу - абстракція TimeProvider, тому "сьогодні" легко зафіксувати в тестах.</summary>
    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
