using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations;

/// <summary>
/// Бронювання - сутність усередині агрегату Room. Створюється та змінюється лише через Room,
/// тому правило "немає перетину дат" неможливо обійти.
/// Гість представлений лише ідентифікатором: його профіль належить контексту Guest Registry.
/// </summary>
public sealed class Booking : Entity
{
    public Guid GuestId { get; private set; }
    public StayPeriod Period { get; private set; } = null!;
    public int GuestsCount { get; private set; }
    public Money TotalPrice { get; private set; } = null!;
    public BookingStatus Status { get; private set; }

    public bool IsActive => Status == BookingStatus.Confirmed;

    private Booking() { } // Для відновлення з БД.

    internal Booking(Guid guestId, StayPeriod period, int guestsCount, Money totalPrice)
    {
        GuestId = guestId;
        Period = period;
        GuestsCount = guestsCount;
        TotalPrice = totalPrice;
        Status = BookingStatus.Confirmed;
    }

    internal void Cancel()
    {
        if (Status == BookingStatus.Cancelled)
            throw new DomainRuleException("Бронювання вже скасовано.");
        Status = BookingStatus.Cancelled;
    }
}
