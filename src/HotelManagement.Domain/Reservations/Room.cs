using HotelManagement.Domain.Common;
using HotelManagement.Domain.Reservations.Events;
namespace HotelManagement.Domain.Reservations;

/// <summary>
/// Корінь агрегату контексту Reservations. Керує своїми бронюваннями й захищає інваріанти:
/// місткість, відсутність перетину дат, бронювання не в минулому, коректне скасування.
/// Успішні зміни стану фіксує доменними подіями RoomBooked і BookingCancelled.
/// </summary>
public sealed class Room : AggregateRoot
{
    public const int MaxCapacity = 6;

    private readonly List<Booking> _bookings = [];

    public RoomNumber Number { get; private set; } = null!;
    public RoomType Type { get; private set; }
    public int Capacity { get; private set; }
    public Money PricePerNight { get; private set; } = null!;

    /// <summary>Версія агрегату для виявлення одночасних змін (оптимістичне блокування).</summary>
    public int Version { get; private set; }

    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();

    private Room() { } // Для EF Core.

    public Room(RoomNumber number, RoomType type, int capacity, Money pricePerNight)
    {
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(pricePerNight);
        if (!Enum.IsDefined(type))
            throw new DomainRuleException("Невідомий тип кімнати.");
        if (capacity is < 1 or > MaxCapacity)
            throw new DomainRuleException($"Місткість кімнати має бути від 1 до {MaxCapacity} осіб.");
        if (pricePerNight.Amount <= 0)
            throw new DomainRuleException("Ціна за ніч має бути більшою за нуль.");
        Number = number;
        Type = type;
        Capacity = capacity;
        PricePerNight = pricePerNight;
    }

    /// <summary>Чи вільна кімната на вказаний період (враховуються лише активні бронювання).</summary>
    public bool IsAvailable(StayPeriod period) =>
        !_bookings.Any(b => b.IsActive && b.Period.Overlaps(period));

    /// <summary>
    /// Бронює кімнату. "Сьогодні" передає прикладний шар - домен не залежить від системного годинника.
    /// </summary>
    public Booking Book(Guid guestId, StayPeriod period, int guestsCount, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(period);
        if (guestId == Guid.Empty)
            throw new DomainRuleException("Потрібен непорожній ідентифікатор гостя.");
        if (period.CheckIn < today)
            throw new DomainRuleException("Не можна бронювати на дату в минулому.");
        if (guestsCount < 1)
            throw new DomainRuleException("Кількість гостей має бути не меншою за 1.");
        if (guestsCount > Capacity)
            throw new DomainRuleException($"Кімната {Number} розрахована максимум на {Capacity} гостей.");
        if (!IsAvailable(period))
            throw new DomainRuleException($"Кімната {Number} уже зайнята на період {period}.");

        var booking = new Booking(guestId, period, guestsCount, PricePerNight.Multiply(period.Nights));
        _bookings.Add(booking);
        Version++;
        Raise(new RoomBooked(Id, Number.Value, booking.Id, guestId, period.CheckIn, period.CheckOut,
            period.Nights, booking.TotalPrice.Amount, booking.TotalPrice.Currency));
        return booking;
    }

    /// <summary>Скасовує бронювання. Після дати заїзду скасування неможливе.</summary>
    public void CancelBooking(Guid bookingId, DateOnly today)
    {
        var booking = _bookings.SingleOrDefault(b => b.Id == bookingId)
            ?? throw new DomainRuleException("Бронювання не належить цій кімнаті.");
        if (booking.Period.CheckIn <= today && booking.IsActive)
            throw new DomainRuleException("Скасувати можна лише до дня заїзду.");
        booking.Cancel();
        Version++;
        Raise(new BookingCancelled(Id, Number.Value, booking.Id, booking.GuestId, booking.Period.CheckIn,
            booking.Period.CheckOut, booking.Period.Nights, booking.TotalPrice.Amount, booking.TotalPrice.Currency));
    }

    public void ChangePrice(Money newPrice)
    {
        ArgumentNullException.ThrowIfNull(newPrice);
        if (newPrice.Amount <= 0)
            throw new DomainRuleException("Ціна за ніч має бути більшою за нуль.");
        PricePerNight = newPrice; // Діє лише на нові бронювання: вартість існуючих зафіксована.
        Version++;
    }
}
