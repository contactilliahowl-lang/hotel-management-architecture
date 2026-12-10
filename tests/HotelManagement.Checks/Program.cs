using HotelManagement.Application.Common;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Reservations;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Guests;
using HotelManagement.Domain.Reservations;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Integration;
using HotelManagement.Infrastructure.Reservations;
using Microsoft.EntityFrameworkCore;

// Консольні перевірки: 1) Domain без БД і HTTP; 2) сценарії Application зі SQLite; 3) взаємодія контекстів.
var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAIL: {name}");
    Console.WriteLine($"PASS: {name}");
    passed++;
}
void Reject(Action action, string name)
{
    try { action(); }
    catch (DomainRuleException) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: operation was accepted");
}
async Task Expect<T>(Func<Task> action, string name) where T : Exception
{
    try { await action(); }
    catch (T) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: expected {typeof(T).Name}");
}

var today = new DateOnly(2027, 3, 1);
DateOnly D(int day) => today.AddDays(day);

// ---------- Domain: Value Objects ----------
Reject(() => new RoomNumber("  "), "Blank room number rejected");
Check(new RoomNumber(" 101a ") == new RoomNumber("101A"), "RoomNumber: value equality and normalization");
Reject(() => new StayPeriod(D(3), D(3)), "Check-out must be after check-in");
Reject(() => new StayPeriod(D(0), D(31)), "Stay longer than 30 nights rejected");
Check(new StayPeriod(D(0), D(3)).Nights == 3, "StayPeriod counts nights");
Check(!new StayPeriod(D(0), D(3)).Overlaps(new StayPeriod(D(3), D(5))), "Check-out day is free for the next guest");
Check(new StayPeriod(D(0), D(3)).Overlaps(new StayPeriod(D(2), D(5))), "Overlapping periods detected");
Reject(() => new Money(-1), "Negative money rejected");
Reject(() => new Email("not-an-email"), "Malformed email rejected");
Check(new Email(" Ivan@Example.COM ") == new Email("ivan@example.com"), "Email normalized to lower case");
Reject(() => new FullName("", "Petrenko"), "Empty first name rejected");

// ---------- Domain: Room aggregate ----------
Reject(() => new Room(new RoomNumber("1"), RoomType.Single, 0, new Money(100)), "Zero capacity rejected");
Reject(() => new Room(new RoomNumber("1"), RoomType.Single, 1, new Money(0)), "Zero price rejected");
var room = new Room(new RoomNumber("102"), RoomType.Double, 2, new Money(1800));
var guestA = Guid.NewGuid();
Reject(() => room.Book(Guid.Empty, new StayPeriod(D(1), D(3)), 1, today), "Empty guest rejected");
Reject(() => room.Book(guestA, new StayPeriod(D(-1), D(2)), 1, today), "Booking in the past rejected");
Reject(() => room.Book(guestA, new StayPeriod(D(1), D(3)), 3, today), "Capacity enforced");
var booking = room.Book(guestA, new StayPeriod(D(1), D(4)), 2, today);
Check(booking.TotalPrice == new Money(5400), "Total price = nights x price per night");
Reject(() => room.Book(Guid.NewGuid(), new StayPeriod(D(2), D(5)), 1, today), "Double booking rejected");
Check(room.Bookings.Count == 1, "Rejected operations do not alter the aggregate");
room.Book(Guid.NewGuid(), new StayPeriod(D(4), D(6)), 1, today);
Check(room.Bookings.Count == 2, "Back-to-back booking accepted");
room.ChangePrice(new Money(2000));
Check(booking.TotalPrice == new Money(5400), "Price change does not alter existing bookings");
room.CancelBooking(booking.Id, today);
Check(!booking.IsActive && room.IsAvailable(new StayPeriod(D(1), D(4))), "Cancelled booking frees the dates");
Reject(() => room.CancelBooking(booking.Id, today), "Double cancellation rejected");
var lateRoom = new Room(new RoomNumber("103"), RoomType.Single, 1, new Money(1000));
var soon = lateRoom.Book(guestA, new StayPeriod(D(1), D(2)), 1, today);
Reject(() => lateRoom.CancelBooking(soon.Id, D(1)), "Cancellation on check-in day rejected");

// ---------- Application + Infrastructure (SQLite) + взаємодія контекстів ----------
var clock = new FixedClock(today);
var guestsFile = Path.Combine(Path.GetTempPath(), $"hotel-guests-{Guid.NewGuid():N}.db");
var roomsFile = Path.Combine(Path.GetTempPath(), $"hotel-rooms-{Guid.NewGuid():N}.db");
var guestsOptions = new DbContextOptionsBuilder<GuestsDbContext>().UseSqlite($"Data Source={guestsFile};Pooling=False").Options;
var roomsOptions = new DbContextOptionsBuilder<ReservationsDbContext>().UseSqlite($"Data Source={roomsFile};Pooling=False").Options;

ReservationService Reservations(ReservationsDbContext r, GuestsDbContext g) =>
    new(new SqliteRoomStore(r), new GuestVerifierAdapter(new GuestDirectory(new SqliteGuestStore(g))), clock);

try
{
    Guid roomId, guestId;
    await using (var g = new GuestsDbContext(guestsOptions))
    await using (var r = new ReservationsDbContext(roomsOptions))
    {
        await g.Database.EnsureCreatedAsync();
        await r.Database.EnsureCreatedAsync();
        var guests = new GuestService(new SqliteGuestStore(g));
        guestId = (await guests.Register("Іван", "Петренко", "ivan@example.com", "+380671234567")).Id;
        await Expect<ConflictException>(() => guests.Register("Інший", "Гість", "IVAN@example.com", null),
            "Guest Registry: duplicate email rejected (409)");

        var reservations = Reservations(r, g);
        roomId = (await reservations.AddRoom("201", "suite", 4, 3500)).Id;
        await Expect<ConflictException>(() => reservations.AddRoom("201", "single", 1, 900), "Duplicate room number rejected");
        await Expect<ApplicationRuleException>(() => reservations.Book(roomId, Guid.NewGuid(), D(1), D(3), 2),
            "Reservations asks Guest Registry: unknown guest cannot book");
        var confirmation = await reservations.Book(roomId, guestId, D(1), D(3), 2);
        Check(confirmation.GuestName == "Іван Петренко" && confirmation.Booking.TotalPrice == 7000,
            "Booking confirmation combines data of both contexts");
    }
    await using (var g = new GuestsDbContext(guestsOptions))
    await using (var r = new ReservationsDbContext(roomsOptions))
    {
        var reservations = Reservations(r, g);
        var saved = await reservations.GetRoom(roomId);
        Check(saved.Bookings.Length == 1 && saved.Bookings[0].CheckIn == D(1) && saved.Bookings[0].Status == "Confirmed",
            "Room and bookings survive a new DbContext");
        await Expect<DomainRuleException>(() => reservations.Book(roomId, guestId, D(2), D(4), 1),
            "Domain rules hold after rehydration");
        Check((await reservations.FindAvailable(D(1), D(3), 1)).Count == 0, "Booked room is not listed as available");
        Check((await reservations.FindAvailable(D(3), D(5), 1)).Count == 1, "Room is available after check-out");
        await Expect<RoomNotFoundException>(() => reservations.GetRoom(Guid.NewGuid()), "Missing room reported (404)");
    }

    // Два запити одночасно прочитали кімнату й бронюють ті самі дати.
    await using var first = new ReservationsDbContext(roomsOptions);
    await using var second = new ReservationsDbContext(roomsOptions);
    var firstStore = new SqliteRoomStore(first);
    var secondStore = new SqliteRoomStore(second);
    var copy1 = (await firstStore.Find(roomId, default))!;
    var copy2 = (await secondStore.Find(roomId, default))!;
    copy1.Book(Guid.NewGuid(), new StayPeriod(D(10), D(12)), 1, today);
    copy2.Book(Guid.NewGuid(), new StayPeriod(D(10), D(12)), 1, today);
    await firstStore.Save(default);
    await Expect<ConflictException>(() => secondStore.Save(default), "Concurrent double booking rejected (409)");
    await using var verify = new ReservationsDbContext(roomsOptions);
    Check((await verify.Rooms.Include(x => x.Bookings).SingleAsync(x => x.Id == roomId)).Bookings.Count == 2,
        "Failed concurrent save leaves no extra booking");
}
finally
{
    foreach (var f in new[] { guestsFile, roomsFile }) if (File.Exists(f)) File.Delete(f);
}
Console.WriteLine($"All {passed} checks passed.");

/// <summary>Фіксований "сьогодні" для відтворюваних перевірок.</summary>
sealed class FixedClock(DateOnly today) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
