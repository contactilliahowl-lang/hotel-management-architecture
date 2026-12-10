using HotelManagement.Application;
using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Notifications;
using HotelManagement.Application.Reservations;
using HotelManagement.Application.Statistics;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Guests;
using HotelManagement.Domain.Guests.Events;
using HotelManagement.Domain.Reservations;
using HotelManagement.Domain.Reservations.Events;
using HotelManagement.Infrastructure;
using HotelManagement.Infrastructure.Events;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Integration;
using HotelManagement.Infrastructure.Reservations;
using HotelManagement.Infrastructure.Statistics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Консольні перевірки: 1) Domain без БД і HTTP; 2) сценарії Application зі SQLite; 3) взаємодія контекстів;
// 4) подієво-орієнтована взаємодія: доменні події, шина, незалежні обробники.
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
var booked = room.DomainEvents.OfType<RoomBooked>().Single();
Check(booked.BookingId == booking.Id && booked.GuestId == guestA && booked.Nights == 3 && booked.TotalPrice == 5400,
    "Event: Room.Book raises RoomBooked with the booking facts");
Reject(() => room.Book(Guid.NewGuid(), new StayPeriod(D(2), D(5)), 1, today), "Double booking rejected");
Check(room.Bookings.Count == 1, "Rejected operations do not alter the aggregate");
Check(room.DomainEvents.Count == 1, "Event: rejected booking raises no event");
room.Book(Guid.NewGuid(), new StayPeriod(D(4), D(6)), 1, today);
Check(room.Bookings.Count == 2, "Back-to-back booking accepted");
room.ChangePrice(new Money(2000));
Check(booking.TotalPrice == new Money(5400), "Price change does not alter existing bookings");
room.CancelBooking(booking.Id, today);
Check(!booking.IsActive && room.IsAvailable(new StayPeriod(D(1), D(4))), "Cancelled booking frees the dates");
Check(room.DomainEvents.OfType<BookingCancelled>().Single().BookingId == booking.Id,
    "Event: CancelBooking raises BookingCancelled");
Check(room.DequeueDomainEvents().Count == 3 && room.DomainEvents.Count == 0,
    "Event: events are handed over once (2 x RoomBooked + BookingCancelled)");
Check(new Guest(new FullName("Марія", "Шевченко"), new Email("maria@example.com"), null).DomainEvents.Single()
    is GuestRegistered { FullName: "Марія Шевченко", Email: "maria@example.com" }, "Event: new Guest raises GuestRegistered");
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

var bus = new RecordingEventBus(); // Фіксує, що й коли опубліковано, без реальних споживачів.
// Без контейнера залежності передаються вручну через конструктор - так само легко підставити заглушки.
var mapper = new RoomMapper();
RoomCatalogService Catalog(ReservationsDbContext r) => new(new SqliteRoomStore(r), mapper);
RoomAvailabilityService Availability(ReservationsDbContext r) => new(new SqliteRoomStore(r), mapper);
BookingService Bookings(ReservationsDbContext r, GuestsDbContext g, IRoomStore? store = null) =>
    new(store ?? new SqliteRoomStore(r), new GuestVerifierAdapter(new GuestDirectory(new SqliteGuestStore(g))), bus,
        mapper, clock);

try
{
    Guid roomId, guestId;
    await using (var g = new GuestsDbContext(guestsOptions))
    await using (var r = new ReservationsDbContext(roomsOptions))
    {
        await g.Database.EnsureCreatedAsync();
        await r.Database.EnsureCreatedAsync();
        var guests = new GuestService(new SqliteGuestStore(g), bus);
        guestId = (await guests.Register("Іван", "Петренко", "ivan@example.com", "+380671234567")).Id;
        await Expect<ConflictException>(() => guests.Register("Інший", "Гість", "IVAN@example.com", null),
            "Guest Registry: duplicate email rejected (409)");
        Check(bus.Published.Count == 1 && bus.Published[0] is GuestRegistered,
            "Event: GuestRegistered published once, rejected registration publishes nothing");

        var catalog = Catalog(r);
        var reservations = Bookings(r, g);
        roomId = (await catalog.AddRoom("201", "suite", 4, 3500)).Id;
        await Expect<ConflictException>(() => catalog.AddRoom("201", "single", 1, 900), "Duplicate room number rejected");
        await Expect<ApplicationRuleException>(() => reservations.Book(roomId, Guid.NewGuid(), D(1), D(3), 2),
            "Reservations asks Guest Registry: unknown guest cannot book");
        var confirmation = await reservations.Book(roomId, guestId, D(1), D(3), 2);
        Check(confirmation.GuestName == "Іван Петренко" && confirmation.Booking.TotalPrice == 7000,
            "Booking confirmation combines data of both contexts");
        Check(bus.Published.Count == 2 && bus.Published[1] is RoomBooked e && e.BookingId == confirmation.Booking.Id,
            "Event: RoomBooked published after the booking is saved");
        var failingSave = Bookings(r, g, new ConflictOnSaveStore(new SqliteRoomStore(r)));
        await Expect<ConflictException>(() => failingSave.Book(roomId, guestId, D(20), D(22), 1),
            "Save conflict is reported (409)");
        Check(bus.Published.Count == 2, "Event: nothing is published when saving fails");
    }
    await using (var g = new GuestsDbContext(guestsOptions))
    await using (var r = new ReservationsDbContext(roomsOptions))
    {
        var reservations = Bookings(r, g);
        var saved = await Catalog(r).GetRoom(roomId);
        Check(saved.Bookings.Length == 1 && saved.Bookings[0].CheckIn == D(1) && saved.Bookings[0].Status == "Confirmed",
            "Room and bookings survive a new DbContext");
        await Expect<DomainRuleException>(() => reservations.Book(roomId, guestId, D(2), D(4), 1),
            "Domain rules hold after rehydration");
        Check((await Availability(r).FindAvailable(D(1), D(3), 1)).Count == 0, "Booked room is not listed as available");
        Check((await Availability(r).FindAvailable(D(3), D(5), 1)).Count == 1, "Room is available after check-out");
        await Expect<RoomNotFoundException>(() => Catalog(r).GetRoom(Guid.NewGuid()), "Missing room reported (404)");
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

// ---------- Event-Driven: справжня шина й обробники з DI-контейнера (як у WebApi) ----------
var dataDir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"hotel-events-{Guid.NewGuid():N}")).FullName;
try
{
    var services = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock);
    services.AddScoped<IEventHandler<RoomBooked>, FailingHandler>(); // Споживач, що завжди падає.
    services.AddInfrastructure(o => o.DataDirectory = dataDir).AddApplication();
    var validate = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
    await using var provider = services.BuildServiceProvider(validate);
    using (var init = provider.CreateScope())
        init.ServiceProvider.GetRequiredService<DatabaseInitializer>().Initialize();

    using var scope = provider.CreateScope();
    var sp = scope.ServiceProvider;
    var sent = sp.GetRequiredService<ISentNotifications>();
    var statistics = sp.GetRequiredService<IBookingStatisticsReader>();
    var maria = await sp.GetRequiredService<GuestService>().Register("Марія", "Шевченко", "maria@example.com", null);
    Check(sent.Recent(10) is [{ Trigger: "GuestRegistered", To: "maria@example.com" }],
        "GuestRegistered > welcome message sent");

    var reservations = sp.GetRequiredService<BookingService>();
    var suite = (await sp.GetRequiredService<RoomCatalogService>().ListRooms()).Single(x => x.Number == "201");
    var confirmed = await reservations.Book(suite.Id, maria.Id, D(5), D(7), 2);
    Check(confirmed.Booking.Status == "Confirmed" && FailingHandler.Calls == 1,
        "Failing consumer is isolated: booking still succeeds");
    var letter = sent.Recent(1).Single();
    Check(letter is { Trigger: "RoomBooked", To: "maria@example.com" } && letter.Body.Contains("7000 UAH"),
        "RoomBooked > confirmation sent to the e-mail from Guest Registry");
    Check((await statistics.GetSnapshot(default)) is { Bookings: 1, BookedNights: 2 } s && s.Revenue["UAH"] == 7000,
        "RoomBooked > statistics projection updated");

    await Expect<DomainRuleException>(() => reservations.Book(suite.Id, maria.Id, D(6), D(8), 1), "Overlapping booking rejected");
    Check(sent.Recent(10).Count == 2 && (await statistics.GetSnapshot(default)).Bookings == 1, "Rejected booking triggers no consumer");

    await reservations.CancelBooking(suite.Id, confirmed.Booking.Id);
    Check(sent.Recent(1).Single() is { Trigger: "BookingCancelled", To: "maria@example.com" },
        "BookingCancelled > cancellation notice sent");
    Check((await statistics.GetSnapshot(default)) is { Cancellations: 1, ActiveBookings: 0, BookedNights: 0 } c && c.Revenue["UAH"] == 0,
        "BookingCancelled > statistics corrected");

    var producerDependencies = new[] { typeof(BookingService), typeof(GuestService) }
        .SelectMany(t => t.GetConstructors().Single().GetParameters()).Select(p => p.ParameterType).ToArray();
    Check(producerDependencies.Contains(typeof(IEventBus)) && !producerDependencies.Any(t =>
            t.Namespace is "HotelManagement.Application.Notifications" or "HotelManagement.Application.Statistics"
            || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEventHandler<>))),
        "Producers depend only on IEventBus, not on consumers");

    // ---------- SOLID ----------
    var applicationAssembly = typeof(BookingService).Assembly;
    Check(applicationAssembly.GetType("HotelManagement.Application.Reservations.ReservationService") is null
          && new[] { typeof(RoomCatalogService), typeof(RoomAvailabilityService), typeof(BookingService) }
              .All(t => sp.GetService(t) is not null),
        "SRP: ReservationService split into catalog, availability and booking services");
    Type[] Deps(Type t) => t.GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToArray();
    Check(Deps(typeof(RoomCatalogService)).SequenceEqual([typeof(IRoomStore), typeof(IRoomMapper)])
          && Deps(typeof(RoomAvailabilityService)).SequenceEqual([typeof(IRoomStore), typeof(IRoomMapper)]),
        "SRP: read and catalog services need neither event bus, Guest Registry nor clock");
    var registered = new ServiceCollection().AddApplication()
        .Select(d => d.ImplementationType).OfType<Type>().Distinct().ToArray();
    var concreteDeps = registered.SelectMany(t => Deps(t).Select(d => (t, d)))
        .Where(x => !x.d.IsInterface && !x.d.IsAbstract).Select(x => $"{x.t.Name}({x.d.Name})").ToArray();
    Check(registered.Length >= 10 && concreteDeps.Length == 0,
        "DIP: every Application service and handler depends only on abstractions" +
        (concreteDeps.Length > 0 ? $" - {string.Join(", ", concreteDeps)}" : ""));
    Check(!applicationAssembly.GetTypes().Any(t => !t.IsAbstract && typeof(IBookingStatisticsWriter).IsAssignableFrom(t))
          && typeof(InMemoryBookingStatistics).Assembly != applicationAssembly,
        "DIP: statistics storage lives in Infrastructure, Application owns only the contract");
    Check(Deps(typeof(CountBookingInStatistics)).SequenceEqual([typeof(IBookingStatisticsWriter)])
          && typeof(IBookingStatisticsWriter).GetMethods().All(m => m.ReturnType == typeof(Task))
          && typeof(IBookingStatisticsReader).GetMethods().Length == 1,
        "ISP: consumers get a write-only contract, the API a read-only one");
    Check(ReferenceEquals(sp.GetRequiredService<IBookingStatisticsWriter>(), statistics),
        "ISP: both contracts are served by one statistics instance");

    // ---------- Dependency Injection та життєві цикли ----------
    var valid = true;
    try { services.BuildServiceProvider(validate).Dispose(); } catch (AggregateException) { valid = false; }
    Check(valid, "DI: container validates every registration and lifetime on build");
    ServiceLifetime Lifetime(Type t) => services.Last(d => d.ServiceType == t).Lifetime;
    Check(Lifetime(typeof(IRoomMapper)) == ServiceLifetime.Transient
          && new[] { typeof(BookingService), typeof(IRoomStore), typeof(IEventBus), typeof(GuestsDbContext) }
              .All(t => Lifetime(t) == ServiceLifetime.Scoped)
          && new[] { typeof(TimeProvider), typeof(INotificationSender), typeof(IBookingStatisticsReader) }
              .All(t => Lifetime(t) == ServiceLifetime.Singleton),
        "DI: lifetimes - Transient mapper, Scoped stores/services/bus, Singleton clock/channel/statistics");
    using (var other = provider.CreateScope())
        Check(ReferenceEquals(sp.GetRequiredService<IRoomStore>(), sp.GetRequiredService<IRoomStore>())
              && !ReferenceEquals(sp.GetRequiredService<IRoomStore>(), other.ServiceProvider.GetRequiredService<IRoomStore>()),
            "DI: Scoped - one store per request, a new one for the next request");
    Check(!ReferenceEquals(sp.GetRequiredService<IRoomMapper>(), sp.GetRequiredService<IRoomMapper>()),
        "DI: Transient - a new mapper on every resolution");

    var captive = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock);
    captive.AddInfrastructure(o => o.DataDirectory = dataDir).AddApplication();
    captive.AddSingleton<IEventBus, InProcessEventBus>(); // як у прикладі з методички
    var rejected = false;
    try { captive.BuildServiceProvider(validate).Dispose(); }
    catch (AggregateException ex) when (ex.InnerExceptions.Any(e => e.Message.Contains("scoped service"))) { rejected = true; }
    Check(rejected, "DI: Singleton bus over Scoped handlers (captive dependency) is rejected at startup");

    var locatorUsers = applicationAssembly.GetTypes().Concat(typeof(InProcessEventBus).Assembly.GetTypes())
        .Where(t => t.GetConstructors().SelectMany(c => c.GetParameters())
            .Any(p => p.ParameterType == typeof(IServiceProvider) || p.ParameterType == typeof(IServiceScopeFactory)))
        .Select(t => t.Name).ToArray();
    Check(locatorUsers.Length == 0, "DI: no service locator - no class takes IServiceProvider" +
        (locatorUsers.Length > 0 ? $" - {string.Join(", ", locatorUsers)}" : ""));
    Check(applicationAssembly.GetType("HotelManagement.Application.Reservations.ReservationMapper") is null
          && Deps(typeof(BookingService)).Contains(typeof(IRoomMapper)),
        "DI: static mapper replaced by IRoomMapper injected through the constructor");

    var badPath = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock);
    badPath.AddInfrastructure(o => o.DataDirectory = Path.Combine(dataDir, "missing"));
    await using (var bad = badPath.BuildServiceProvider())
        await Expect<Microsoft.Extensions.Options.OptionsValidationException>(() =>
                Task.FromResult(bad.GetRequiredService<Microsoft.Extensions.Options.IOptions<StorageOptions>>().Value),
            "DI: storage folder comes from validated options - a missing folder is rejected");
}
finally
{
    SqliteConnection.ClearAllPools();
    Directory.Delete(dataDir, recursive: true);
}
Console.WriteLine($"All {passed} checks passed.");

/// <summary>Шина-заглушка: лише запам'ятовує опубліковані події.</summary>
sealed class RecordingEventBus : IEventBus
{
    public List<object> Published { get; } = [];
    public Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class
    {
        Published.Add(evt);
        return Task.CompletedTask;
    }
}

/// <summary>Споживач, який завжди падає: перевіряє, що збій однієї реакції не ламає решту.</summary>
sealed class FailingHandler : IEventHandler<RoomBooked>
{
    public static int Calls;
    public Task HandleAsync(RoomBooked evt, CancellationToken ct)
    {
        Calls++;
        throw new InvalidOperationException("Consumer is down.");
    }
}

/// <summary>Сховище, у якого збереження завжди завершується конфліктом версій.</summary>
sealed class ConflictOnSaveStore(IRoomStore inner) : IRoomStore
{
    public Task<IReadOnlyList<Room>> List(CancellationToken ct) => inner.List(ct);
    public Task<Room?> Find(Guid id, CancellationToken ct) => inner.Find(id, ct);
    public Task<bool> NumberTaken(RoomNumber number, CancellationToken ct) => inner.NumberTaken(number, ct);
    public Task Add(Room room, CancellationToken ct) => inner.Add(room, ct);
    public Task Save(CancellationToken ct) => throw new ConflictException("Кімната одночасно змінилася.");
}

/// <summary>Фіксований "сьогодні" для відтворюваних перевірок.</summary>
sealed class FixedClock(DateOnly today) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
