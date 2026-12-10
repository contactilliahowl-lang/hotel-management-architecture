using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations;

public sealed class Booking : Entity
{
    public Guid GuestId { get; private set; }
    public StayPeriod Period { get; private set; } = null!;
    public int GuestsCount { get; private set; }
    public Money TotalPrice { get; private set; } = null!;
    public BookingStatus Status { get; private set; }

    public bool IsActive => Status == BookingStatus.Confirmed;

    private Booking() { }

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
