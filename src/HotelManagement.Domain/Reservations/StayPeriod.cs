using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations;

/// <summary>
/// Value Object: період проживання [CheckIn; CheckOut). День виїзду не є ночівлею,
/// тому виїзд одного гостя й заїзд іншого в той самий день не перетинаються.
/// </summary>
public sealed record StayPeriod
{
    public const int MaxNights = 30;

    public DateOnly CheckIn { get; }
    public DateOnly CheckOut { get; }
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;

    public StayPeriod(DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn)
            throw new DomainRuleException("Дата виїзду має бути пізнішою за дату заїзду.");
        if (checkOut.DayNumber - checkIn.DayNumber > MaxNights)
            throw new DomainRuleException($"Тривалість проживання не може перевищувати {MaxNights} ночей.");
        CheckIn = checkIn;
        CheckOut = checkOut;
    }

    public bool Overlaps(StayPeriod other) => CheckIn < other.CheckOut && other.CheckIn < CheckOut;

    public override string ToString() => $"з {CheckIn:yyyy-MM-dd} по {CheckOut:yyyy-MM-dd}";
}
