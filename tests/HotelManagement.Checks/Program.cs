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
using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;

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

// Domain: value objects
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

// Domain: агрегат Room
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

// Application та Infrastructure (SQLite)
var clock = new FixedClock(today);
var guestsFile = Path.Combine(Path.GetTempPath(), $"hotel-guests-{Guid.NewGuid():N}.db");
var roomsFile = Path.Combine(Path.GetTempPath(), $"hotel-rooms-{Guid.NewGuid():N}.db");
var guestsOptions = new DbContextOptionsBuilder<GuestsDbContext>().UseSqlite($"Data Source={guestsFile};Pooling=False").Options;
var roomsOptions = new DbContextOptionsBuilder<ReservationsDbContext>().UseSqlite($"Data Source={roomsFile};Pooling=False").Options;

var bus = new RecordingEventBus();
var mapper = new RoomMapper();
RoomCatalogService Catalog(ReservationsDbContext r) => new(new RoomRepository(r), new ReservationsUnitOfWork(r), mapper);
RoomAvailabilityService Availability(ReservationsDbContext r) => new(new RoomRepository(r), mapper);
BookingService Bookings(ReservationsDbContext r, GuestsDbContext g, IReservationsUnitOfWork? unitOfWork = null) =>
    new(new RoomRepository(r), unitOfWork ?? new ReservationsUnitOfWork(r),
        new GuestVerifierAdapter(new GuestDirectory(new GuestRepository(g))), bus, mapper, clock);

try
{
    Guid roomId, guestId;
    await using (var g = new GuestsDbContext(guestsOptions))
    await using (var r = new ReservationsDbContext(roomsOptions))
    {
        await g.Database.EnsureCreatedAsync();
        await r.Database.EnsureCreatedAsync();
        var guests = new GuestService(new GuestRepository(g), new GuestRegistryUnitOfWork(g), bus, new GuestMapper());
        guestId = (await guests.Register(new("Іван", "Петренко", "ivan@example.com", "+380671234567"))).Id;
        await Expect<ConflictException>(() => guests.Register(new("Інший", "Гість", "IVAN@example.com", null)),
            "Guest Registry: duplicate email rejected (409)");
        Check(bus.Published.Count == 1 && bus.Published[0] is GuestRegistered,
            "Event: GuestRegistered published once, rejected registration publishes nothing");

        var catalog = Catalog(r);
        var reservations = Bookings(r, g);
        roomId = (await catalog.AddRoom(new("201", "suite", 4, 3500))).Id;
        await Expect<ConflictException>(() => catalog.AddRoom(new("201", "single", 1, 900)), "Duplicate room number rejected");
        await Expect<ApplicationRuleException>(() => reservations.Book(roomId, new(Guid.NewGuid(), D(1), D(3), 2)),
            "Reservations asks Guest Registry: unknown guest cannot book");
        var confirmation = await reservations.Book(roomId, new(guestId, D(1), D(3), 2));
        Check(confirmation.GuestName == "Іван Петренко" && confirmation.Booking.TotalPrice == 7000,
            "Booking confirmation combines data of both contexts");
        Check(bus.Published.Count == 2 && bus.Published[1] is RoomBooked e && e.BookingId == confirmation.Booking.Id,
            "Event: RoomBooked published after the booking is saved");
        var failingSave = Bookings(r, g, new ConflictOnCommitUnitOfWork());
        await Expect<ConflictException>(() => failingSave.Book(roomId, new(guestId, D(20), D(22), 1)),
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
        await Expect<DomainRuleException>(() => reservations.Book(roomId, new(guestId, D(2), D(4), 1)),
            "Domain rules hold after rehydration");
        Check((await Availability(r).FindAvailable(new(D(1), D(3), 1))).Count == 0, "Booked room is not listed as available");
        Check((await Availability(r).FindAvailable(new(D(3), D(5), 1))).Count == 1, "Room is available after check-out");
        await Expect<RoomNotFoundException>(() => Catalog(r).GetRoom(Guid.NewGuid()), "Missing room reported (404)");
    }

    await using var first = new ReservationsDbContext(roomsOptions);
    await using var second = new ReservationsDbContext(roomsOptions);
    var copy1 = (await new RoomRepository(first).GetById(roomId, default))!;
    var copy2 = (await new RoomRepository(second).GetById(roomId, default))!;
    copy1.Book(Guid.NewGuid(), new StayPeriod(D(10), D(12)), 1, today);
    copy2.Book(Guid.NewGuid(), new StayPeriod(D(10), D(12)), 1, today);
    await new ReservationsUnitOfWork(first).Commit(default);
    await Expect<ConflictException>(() => new ReservationsUnitOfWork(second).Commit(default),
        "Concurrent double booking rejected (409)");
    await using var verify = new ReservationsDbContext(roomsOptions);
    Check((await verify.Rooms.Include(x => x.Bookings).SingleAsync(x => x.Id == roomId)).Bookings.Count == 2,
        "Failed concurrent save leaves no extra booking");
}
finally
{
    foreach (var f in new[] { guestsFile, roomsFile }) if (File.Exists(f)) File.Delete(f);
}

// Події
var dataDir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"hotel-events-{Guid.NewGuid():N}")).FullName;
try
{
    var services = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock);
    services.AddScoped<IEventHandler<RoomBooked>, FailingHandler>();
    services.AddInfrastructure(o => o.DataDirectory = dataDir).AddApplication();
    var validate = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
    await using var provider = services.BuildServiceProvider(validate);
    using (var init = provider.CreateScope())
        init.ServiceProvider.GetRequiredService<DatabaseInitializer>().Initialize();

    using var scope = provider.CreateScope();
    var sp = scope.ServiceProvider;
    var sent = sp.GetRequiredService<ISentNotifications>();
    var statistics = sp.GetRequiredService<IBookingStatisticsReader>();
    var maria = await sp.GetRequiredService<GuestService>().Register(new("Марія", "Шевченко", "maria@example.com", null));
    Check(sent.Recent(10) is [{ Trigger: "GuestRegistered", To: "maria@example.com" }],
        "GuestRegistered > welcome message sent");

    var reservations = sp.GetRequiredService<BookingService>();
    var suite = (await sp.GetRequiredService<RoomCatalogService>().ListRooms()).Single(x => x.Number == "201");
    var confirmed = await reservations.Book(suite.Id, new(maria.Id, D(5), D(7), 2));
    Check(confirmed.Booking.Status == "Confirmed" && FailingHandler.Calls == 1,
        "Failing consumer is isolated: booking still succeeds");
    var letter = sent.Recent(1).Single();
    Check(letter is { Trigger: "RoomBooked", To: "maria@example.com" } && letter.Body.Contains("7000 UAH"),
        "RoomBooked > confirmation sent to the e-mail from Guest Registry");
    Check((await statistics.GetSnapshot(default)) is { Bookings: 1, BookedNights: 2 } s && s.Revenue["UAH"] == 7000,
        "RoomBooked > statistics projection updated");

    await Expect<DomainRuleException>(() => reservations.Book(suite.Id, new(maria.Id, D(6), D(8), 1)), "Overlapping booking rejected");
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

    // SOLID
    var applicationAssembly = typeof(BookingService).Assembly;
    Check(applicationAssembly.GetType("HotelManagement.Application.Reservations.ReservationService") is null
          && new[] { typeof(RoomCatalogService), typeof(RoomAvailabilityService), typeof(BookingService) }
              .All(t => sp.GetService(t) is not null),
        "SRP: ReservationService split into catalog, availability and booking services");
    Type[] Deps(Type t) => t.GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToArray();
    Check(Deps(typeof(RoomCatalogService)).SequenceEqual([typeof(IRoomRepository), typeof(IReservationsUnitOfWork), typeof(IRoomMapper)])
          && Deps(typeof(RoomAvailabilityService)).SequenceEqual([typeof(IRoomRepository), typeof(IRoomMapper)]),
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

    // Dependency Injection
    var valid = true;
    try { services.BuildServiceProvider(validate).Dispose(); } catch (AggregateException) { valid = false; }
    Check(valid, "DI: container validates every registration and lifetime on build");
    ServiceLifetime Lifetime(Type t) => services.Last(d => d.ServiceType == t).Lifetime;
    Check(Lifetime(typeof(IRoomMapper)) == ServiceLifetime.Transient
          && new[] { typeof(BookingService), typeof(IRoomRepository), typeof(IEventBus), typeof(GuestsDbContext) }
              .All(t => Lifetime(t) == ServiceLifetime.Scoped)
          && new[] { typeof(TimeProvider), typeof(INotificationSender), typeof(IBookingStatisticsReader) }
              .All(t => Lifetime(t) == ServiceLifetime.Singleton),
        "DI: lifetimes - Transient mapper, Scoped repositories/services/bus, Singleton clock/channel/statistics");
    using (var other = provider.CreateScope())
        Check(ReferenceEquals(sp.GetRequiredService<IRoomRepository>(), sp.GetRequiredService<IRoomRepository>())
              && !ReferenceEquals(sp.GetRequiredService<IRoomRepository>(), other.ServiceProvider.GetRequiredService<IRoomRepository>()),
            "DI: Scoped - one repository per request, a new one for the next request");
    Check(!ReferenceEquals(sp.GetRequiredService<IRoomMapper>(), sp.GetRequiredService<IRoomMapper>()),
        "DI: Transient - a new mapper on every resolution");

    var captive = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock);
    captive.AddInfrastructure(o => o.DataDirectory = dataDir).AddApplication();
    captive.AddSingleton<IEventBus, InProcessEventBus>();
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

    // Repository та Unit of Work
    Type[] repositoryContracts = [typeof(IRoomRepository), typeof(IGuestRepository)];
    Check(repositoryContracts.All(t => !typeof(IUnitOfWork).IsAssignableFrom(t)
              && !t.GetMethods().Any(m => m.Name is "Save" or "Commit" or "SaveChanges")),
        "Repository: repositories only collect aggregates, saving belongs to Unit of Work");
    var leakedTypes = repositoryContracts.SelectMany(t => t.GetMethods())
        .SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType))
        .Where(t => t.FullName?.Contains("Queryable") == true || t.FullName?.Contains("EntityFramework") == true).ToArray();
    Check(leakedTypes.Length == 0 && !applicationAssembly.GetReferencedAssemblies()
              .Any(a => a.Name!.StartsWith("Microsoft.EntityFrameworkCore")),
        "Repository: no ORM details leak into Application (no EF Core reference, no IQueryable)");
    var operationDeps = new[] { typeof(BookingService), typeof(RoomCatalogService), typeof(GuestService) }.SelectMany(Deps).ToArray();
    Check(operationDeps.Contains(typeof(IReservationsUnitOfWork)) && operationDeps.Contains(typeof(IGuestRegistryUnitOfWork))
          && !operationDeps.Any(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t)),
        "Unit of Work: Application services depend on repository and Unit of Work abstractions only");

    async Task<Room?> Find(Guid id)
    {
        using var fresh = provider.CreateScope();
        return await fresh.ServiceProvider.GetRequiredService<IRoomRepository>().GetById(id, default);
    }
    async Task<Room> Reload(Guid id) => (await Find(id))!;
    using (var draft = provider.CreateScope())
    {
        var repository = draft.ServiceProvider.GetRequiredService<IRoomRepository>();
        var penthouse = new Room(new RoomNumber("301"), RoomType.Suite, 4, new Money(5000));
        repository.Add(penthouse);
        var visibleBefore = await Find(penthouse.Id) is not null;
        await draft.ServiceProvider.GetRequiredService<IReservationsUnitOfWork>().Commit(default);
        Check(!visibleBefore && await Find(penthouse.Id) is not null,
            "Unit of Work: added room is invisible until Commit, then persisted");
    }

    var rooms = (await sp.GetRequiredService<RoomCatalogService>().ListRooms()).ToDictionary(x => x.Number, x => x.Id);
    var stay = await reservations.Book(rooms["201"], new(maria.Id, D(14), D(16), 2));
    var moved = await reservations.MoveBooking(rooms["201"], stay.Booking.Id, new(rooms["102"]));
    var (from, to) = (await Reload(rooms["201"]), await Reload(rooms["102"]));
    Check(!from.Bookings.Single(b => b.Id == stay.Booking.Id).IsActive && moved.ToRoomNumber == "102" && moved.FromRoomNumber == "201"
          && to.Bookings.Single(b => b.Id == moved.Booking.Id) is { IsActive: true, GuestsCount: 2 } m
          && m.Period.CheckIn == D(14) && m.Period.CheckOut == D(16),
        "Unit of Work: moving a booking changes two rooms in one Commit");
    Check(sent.Recent(2) is [{ Trigger: "RoomBooked" }, { Trigger: "BookingCancelled" }],
        "Unit of Work: events of both rooms are published after the Commit");

    await reservations.Book(rooms["101"], new(maria.Id, D(14), D(16), 1));
    await Expect<DomainRuleException>(() => reservations.MoveBooking(rooms["102"], moved.Booking.Id, new(rooms["101"])),
        "Unit of Work: move into an occupied room is rejected");
    Check((await Reload(rooms["102"])).Bookings.Single(b => b.Id == moved.Booking.Id).IsActive
          && (await Reload(rooms["101"])).Bookings.Count == 1,
        "Unit of Work: a rejected move commits nothing (booking stays in its room)");

    using (var request = provider.CreateScope())
    {
        var repository = request.ServiceProvider.GetRequiredService<IRoomRepository>();
        var source = (await repository.GetById(rooms["102"], default))!;
        var target = (await repository.GetById(rooms["201"], default))!;
        source.CancelBooking(moved.Booking.Id, today);
        target.Book(maria.Id, new StayPeriod(D(14), D(16)), 2, today);
        using (var concurrent = provider.CreateScope())
            await concurrent.ServiceProvider.GetRequiredService<BookingService>().Book(rooms["201"], new(maria.Id, D(20), D(21), 1));
        await Expect<ConflictException>(() => request.ServiceProvider.GetRequiredService<IReservationsUnitOfWork>().Commit(default),
            "Unit of Work: a concurrency failure at Commit is reported (409)");
    }
    Check((await Reload(rooms["102"])).Bookings.Single(b => b.Id == moved.Booking.Id).IsActive
          && (await Reload(rooms["201"])).Bookings.Count(b => b.IsActive) == 1,
        "Unit of Work: failed Commit rolls back the whole operation (first room unchanged too)");

    // DTO та мапінг
    var domainAssembly = typeof(Room).Assembly;
    bool ExposesDomain(Type t, HashSet<Type> seen)
    {
        if (!seen.Add(t)) return false;
        if (t.Assembly == domainAssembly) return true;
        if (t.IsArray) return ExposesDomain(t.GetElementType()!, seen);
        if (t.IsGenericType && t.GetGenericArguments().Any(a => ExposesDomain(a, seen))) return true;
        return t.Assembly == applicationAssembly && t.GetProperties().Any(p => ExposesDomain(p.PropertyType, seen));
    }
    Type[] apiServices = [typeof(GuestService), typeof(RoomCatalogService), typeof(RoomAvailabilityService), typeof(BookingService)];
    var leaks = apiServices.SelectMany(s => s.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType).Select(t => (m, t)))
        .Where(x => ExposesDomain(x.t, [])).Select(x => $"{x.m.DeclaringType!.Name}.{x.m.Name}").Distinct().ToArray();
    Check(leaks.Length == 0, "DTO: services used by the API take and return only DTOs - no domain type crosses the boundary" +
        (leaks.Length > 0 ? $" - {string.Join(", ", leaks)}" : ""));

    var dtoTypes = applicationAssembly.GetTypes()
        .Where(t => t.Name.EndsWith("Dto") || t.Name.EndsWith("Command") || t.Name.EndsWith("Query")).ToArray();
    var behaviour = dtoTypes.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(m => !m.IsSpecialName && !m.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)))
        .Select(m => $"{t.Name}.{m.Name}")).ToArray();
    Check(dtoTypes.Length >= 15 && dtoTypes.All(t => t.IsSealed && t.GetMethod("<Clone>$") is not null) && behaviour.Length == 0,
        $"DTO: {dtoTypes.Length} input/output DTOs are sealed records with data only - no business logic" +
        (behaviour.Length > 0 ? $" - {string.Join(", ", behaviour)}" : ""));

    string[] Props(Type t) => t.GetProperties().Select(p => p.Name).ToArray();
    Check(!Props(typeof(RoomListItemDto)).Intersect(["Bookings", "GuestId"]).Any() && !Props(typeof(GuestListItemDto)).Contains("Phone")
          && Props(typeof(RoomDetailsDto)).Contains("Bookings") && Props(typeof(GuestDetailsDto)).Contains("Phone"),
        "DTO: list views carry only what they need - no bookings or guest ids in the room list, no phone in the guest list");
    Type Result(Type service, string method)
    {
        var t = service.GetMethod(method)!.ReturnType;
        return t.GetGenericArguments()[0];
    }
    Type[] results = [Result(typeof(BookingService), "Book"), Result(typeof(BookingService), "MoveBooking"),
        Result(typeof(BookingService), "CancelBooking"), Result(typeof(RoomCatalogService), "ListRooms"),
        Result(typeof(RoomCatalogService), "GetRoom")];
    Check(results.Distinct().Count() == results.Length,
        "DTO: each operation has its own result DTO (book, move, cancel, room list, room details)");

    var mapped = new Room(new RoomNumber("401"), RoomType.Double, 2, new Money(2000));
    mapped.Book(guestA, new StayPeriod(D(1), D(3)), 2, today);
    var dropped = mapped.Book(guestA, new StayPeriod(D(5), D(6)), 1, today);
    mapped.CancelBooking(dropped.Id, today);
    var roomMapper = sp.GetRequiredService<IRoomMapper>();
    Check(roomMapper.ToListItem(mapped) is { Number: "401", Type: "Double", PricePerNight: 2000, Currency: "UAH", ActiveBookings: 1 }
          && roomMapper.ToDetails(mapped).Bookings is [{ Status: "Confirmed", Nights: 2, TotalPrice: 4000 }, { Status: "Cancelled" }]
          && roomMapper.ToCancelled(mapped, dropped) is { RoomNumber: "401", Status: "Cancelled" },
        "Mapping: Value Objects, enums and totals become plain DTO fields");
    var guestMapper = sp.GetRequiredService<IGuestMapper>();
    var olena = new Guest(new FullName("Олена", "Коваленко"), new Email("Olena@Example.com"), "+380501112233");
    Check(guestMapper.ToListItem(olena) is { FullName: "Олена Коваленко", Email: "olena@example.com" }
          && guestMapper.ToDetails(olena) is { FirstName: "Олена", LastName: "Коваленко", Phone: "+380501112233" }
          && Deps(typeof(GuestService)).Contains(typeof(IGuestMapper))
          && !apiServices.Any(s => s.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
              .Any(m => m.Name.StartsWith("ToDto"))),
        "Mapping: Guest Registry maps through injected IGuestMapper - no private ToDto left in services");
    await Expect<DomainRuleException>(() => sp.GetRequiredService<RoomCatalogService>().AddRoom(new AddRoomCommand("501", "single", 0, 100)),
        "DTO: a command only carries input - domain rules still reject invalid data (capacity 0)");

    // Межі модулів
    Assembly[] solution = [domainAssembly, applicationAssembly, typeof(InProcessEventBus).Assembly];
    var projectRefs = solution.ToDictionary(a => a.GetName().Name!, a => a.GetReferencedAssemblies()
        .Select(r => r.Name!).Where(n => n.StartsWith("HotelManagement")).Order().ToArray());
    Check(projectRefs["HotelManagement.Domain"].Length == 0
          && projectRefs["HotelManagement.Application"].SequenceEqual(["HotelManagement.Domain"])
          && !projectRefs.Values.Any(r => r.Contains("HotelManagement.WebApi")),
        "Architecture: layers point inwards - Domain depends on nothing, Application only on Domain");

    const BindingFlags AllMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    IEnumerable<Type> Expand(Type t) => t.IsArray || t.IsByRef ? Expand(t.GetElementType()!)
        : t.IsGenericType ? t.GetGenericArguments().SelectMany(Expand).Prepend(t.GetGenericTypeDefinition()) : [t];
    Type[] Uses(Type t) => t.GetFields(AllMembers).Select(f => f.FieldType)
        .Concat(t.GetProperties(AllMembers).Select(x => x.PropertyType))
        .Concat(t.GetConstructors(AllMembers).SelectMany(c => c.GetParameters()).Select(x => x.ParameterType))
        .Concat(t.GetMethods(AllMembers).SelectMany(m => m.GetParameters().Select(x => x.ParameterType).Append(m.ReturnType)))
        .Concat(t.GetInterfaces()).Append(t.BaseType ?? typeof(object))
        .SelectMany(Expand).Where(u => u.Assembly.GetName().Name!.StartsWith("HotelManagement")).Distinct().ToArray();
    string? Module(Type t) => t.Namespace switch
    {
        { } ns when ns.Contains(".Reservations") => "Reservations",
        { } ns when ns.Contains(".Guests") => "Guest Registry",
        _ => null
    };
    Type Root(Type t) => t.DeclaringType is { } d ? Root(d) : t;
    var allTypes = solution.SelectMany(a => a.GetTypes()).ToArray();
    var crossings = allTypes.Where(t => Module(t) is not null)
        .SelectMany(t => Uses(t).Where(u => Module(u) is { } m && m != Module(t)).Select(u => $"{Root(t).Name} > {u.Name}"))
        .Distinct().ToArray();
    Check(crossings.Length == 0, "Architecture: Reservations and Guest Registry modules never reference each other directly" +
        (crossings.Length > 0 ? $" - {string.Join(", ", crossings)}" : ""));

    Type[] guestRegistryContract = [typeof(IGuestDirectory), typeof(GuestSummary), typeof(GuestRegistered)];
    var internalsUsed = allTypes
        .Where(t => Module(t) is null && !Root(t).Name.Contains("DependencyInjection") && Root(t) != typeof(DatabaseInitializer))
        .SelectMany(t => Uses(t).Where(u => Module(u) == "Guest Registry" && !guestRegistryContract.Contains(u))
            .Select(u => $"{Root(t).Name} > {u.Name}"))
        .Distinct().ToArray();
    Check(internalsUsed.Length == 0,
        "Architecture: other modules reach Guest Registry only through its published contract (IGuestDirectory, GuestSummary, GuestRegistered)" +
        (internalsUsed.Length > 0 ? $" - {string.Join(", ", internalsUsed)}" : ""));

    using (var dbScope = provider.CreateScope())
    {
        bool OwnOrShared(Type t, string module) => Module(t) == module || t.Namespace == "HotelManagement.Domain.Common";
        var guestTables = dbScope.ServiceProvider.GetRequiredService<GuestsDbContext>().Model.GetEntityTypes().Select(e => e.ClrType).ToArray();
        var roomTables = dbScope.ServiceProvider.GetRequiredService<ReservationsDbContext>().Model.GetEntityTypes().Select(e => e.ClrType).ToArray();
        Check(guestTables.Contains(typeof(Guest)) && roomTables.Contains(typeof(Room))
              && guestTables.All(t => OwnOrShared(t, "Guest Registry")) && roomTables.All(t => OwnOrShared(t, "Reservations")),
            "Architecture: database per module - each DbContext maps only its own module's aggregates");
    }

    // Компроміси розподіленої архітектури (прототипи)
    BookingService BookingWith(IServiceProvider s, IGuestVerifier verifier) => new(s.GetRequiredService<IRoomRepository>(),
        s.GetRequiredService<IReservationsUnitOfWork>(), verifier, s.GetRequiredService<IEventBus>(),
        s.GetRequiredService<IRoomMapper>(), clock);
    var latency = TimeSpan.FromMilliseconds(60);
    var watch = Stopwatch.StartNew();
    using (var s1 = provider.CreateScope())
        await BookingWith(s1.ServiceProvider, s1.ServiceProvider.GetRequiredService<IGuestVerifier>())
            .Book(rooms["101"], new(maria.Id, D(40), D(41), 1));
    var inProcess = watch.Elapsed;
    watch.Restart();
    using (var s2 = provider.CreateScope())
        await BookingWith(s2.ServiceProvider, new RemoteGuestRegistry(s2.ServiceProvider.GetRequiredService<IGuestVerifier>(), latency))
            .Book(rooms["101"], new(maria.Id, D(42), D(43), 1));
    var overNetwork = watch.Elapsed;
    Check(overNetwork >= latency, "Trade-off: a synchronous call to a remote Guest Registry adds network latency to every booking");
    Console.WriteLine($"      measured: in-process {inProcess.TotalMilliseconds:0} ms, remote call (+{latency.TotalMilliseconds:0} ms) {overNetwork.TotalMilliseconds:0} ms");
    using (var s3 = provider.CreateScope())
    {
        var down = new RemoteGuestRegistry(s3.ServiceProvider.GetRequiredService<IGuestVerifier>(), TimeSpan.Zero) { Down = true };
        await Expect<HttpRequestException>(() => BookingWith(s3.ServiceProvider, down).Book(rooms["101"], new(maria.Id, D(44), D(45), 1)),
            "Trade-off: if Guest Registry is down, synchronous booking fails too (availability of both services multiplies)");
    }

    var replica = new GuestReplica();
    var petro = await sp.GetRequiredService<GuestService>().Register(new("Петро", "Іваненко", "petro@example.com", null));
    var notDelivered = new GuestRegistered(petro.Id, "Петро Іваненко", petro.Email);
    using (var s4 = provider.CreateScope())
        await Expect<ApplicationRuleException>(() => BookingWith(s4.ServiceProvider, replica).Book(rooms["101"], new(petro.Id, D(46), D(47), 1)),
            "Trade-off: an event-fed replica is eventually consistent - a new guest cannot book until the event arrives");
    await replica.HandleAsync(notDelivered, default);
    using (var s5 = provider.CreateScope())
        Check((await BookingWith(s5.ServiceProvider, replica).Book(rooms["101"], new(petro.Id, D(46), D(47), 1))).GuestName == "Петро Іваненко",
            "Trade-off: after the event arrives the replica lets bookings work with Guest Registry down (availability kept)");

    // Валідація (FluentValidation)
    using var validationScope = provider.CreateScope();
    var vs = validationScope.ServiceProvider;
    string[] Fields<T>(T input) => vs.GetRequiredService<IValidator<T>>().Validate(input).Errors.Select(e => e.PropertyName).ToArray();
    async Task<string[]> FieldsAsync<T>(T input) =>
        (await vs.GetRequiredService<IValidator<T>>().ValidateAsync(input)).Errors.Select(e => e.PropertyName).ToArray();

    var registry = vs.GetRequiredService<IServiceProviderIsService>();
    var inputTypes = applicationAssembly.GetTypes().Where(t => t.Name.EndsWith("Command") || t.Name.EndsWith("Query")).ToArray();
    var unvalidated = inputTypes.Where(t => !registry.IsService(typeof(IValidator<>).MakeGenericType(t))).Select(t => t.Name).ToArray();
    Check(inputTypes.Length == 6 && unvalidated.Length == 0, "Validation: every command and query has a FluentValidation validator in DI" +
        (unvalidated.Length > 0 ? $" - missing: {string.Join(", ", unvalidated)}" : ""));

    var badBooking = await FieldsAsync(new BookRoomCommand(Guid.Empty, D(-3), D(-5), 0));
    Check(badBooking.Order().SequenceEqual(["CheckIn", "CheckOut", "GuestId", "GuestsCount"]),
        "Validation: all errors of a booking come back at once (the domain stops at the first one)");
    Check(Fields(new FindAvailableRoomsQuery(D(5), D(3), null)).SequenceEqual(["CheckOut"])
          && Fields(new FindAvailableRoomsQuery(D(5), D(5 + StayPeriod.MaxNights + 1), null)).SequenceEqual(["CheckOut"])
          && Fields(new FindAvailableRoomsQuery(D(StayDatesValidator.BookingHorizonDays + 1), D(StayDatesValidator.BookingHorizonDays + 2), null)).SequenceEqual(["CheckIn"]),
        "Validation: semantic rules - check-out after check-in, at most 30 nights, booking horizon of one year");
    Check(Fields(new AddRoomCommand("701", "Suite", 1, 3000)).SequenceEqual(["Capacity"])
          && Fields(new AddRoomCommand("7 01", "Penthouse", 9, 0.555m)).Order().SequenceEqual(["Capacity", "Number", "PricePerNight", "Type"]),
        "Validation: room rules - number format, known type, capacity, price; a suite needs at least 2 guests");
    Check((await FieldsAsync(new BookRoomCommand(Guid.NewGuid(), D(70), D(72), 1))).SequenceEqual(["GuestId"])
          && (await FieldsAsync(new BookRoomCommand(maria.Id, D(70), D(72), 1))).Length == 0,
        "Validation: rule with data access - the guest must be registered in Guest Registry (async, via IGuestVerifier)");
    var bookedAfterValidation = await vs.GetRequiredService<BookingService>().Book(rooms["101"], new(maria.Id, D(70), D(72), 1));
    Check(bookedAfterValidation.Booking.Nights == 2, "Validation: a command accepted by the validator is accepted by the domain too");

    var registerErrors = vs.GetRequiredService<IValidator<RegisterGuestCommand>>().Validate(new RegisterGuestCommand("", "Коваль", "bad-email", "12")).Errors;
    var contactErrors = vs.GetRequiredService<IValidator<UpdateGuestContactsCommand>>().Validate(new UpdateGuestContactsCommand("bad-email", "12")).Errors;
    Check(registerErrors.Select(e => e.PropertyName).SequenceEqual(["FirstName", "Email", "Phone"])
          && contactErrors.Select(e => e.ErrorMessage).SequenceEqual(registerErrors.Skip(1).Select(e => e.ErrorMessage)),
        "Validation: email and phone rules are written once and reused by registration and contact update");
    await Expect<DomainRuleException>(() => vs.GetRequiredService<GuestService>().Register(new("Олег", "Коваль", "bad-email", null)),
        "Validation: without the validator the domain still rejects bad data (last line of defence)");
}
finally
{
    SqliteConnection.ClearAllPools();
    Directory.Delete(dataDir, recursive: true);
}
Console.WriteLine($"All {passed} checks passed.");

sealed class RecordingEventBus : IEventBus
{
    public List<object> Published { get; } = [];
    public Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct) where TEvent : class
    {
        Published.Add(evt);
        return Task.CompletedTask;
    }
}

sealed class FailingHandler : IEventHandler<RoomBooked>
{
    public static int Calls;
    public Task HandleAsync(RoomBooked evt, CancellationToken ct)
    {
        Calls++;
        throw new InvalidOperationException("Consumer is down.");
    }
}

sealed class ConflictOnCommitUnitOfWork : IReservationsUnitOfWork
{
    public Task Commit(CancellationToken ct) => throw new ConflictException("Кімната одночасно змінилася.");
}

// Прототип: Guest Registry як віддалений сервіс (затримка мережі, недоступність)
sealed class RemoteGuestRegistry(IGuestVerifier inner, TimeSpan latency) : IGuestVerifier
{
    public bool Down { get; init; }
    public async Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct)
    {
        await Task.Delay(latency, ct);
        if (Down) throw new HttpRequestException("Guest Registry is unavailable.");
        return await inner.GetBookableGuestName(guestId, ct);
    }
}

// Прототип: копія гостей у Reservations, яку оновлюють події
sealed class GuestReplica : IGuestVerifier, IEventHandler<GuestRegistered>
{
    private readonly ConcurrentDictionary<Guid, string> _names = new();
    public Task HandleAsync(GuestRegistered evt, CancellationToken ct)
    {
        _names[evt.GuestId] = evt.FullName;
        return Task.CompletedTask;
    }
    public Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct) =>
        Task.FromResult(_names.TryGetValue(guestId, out var name) ? name : null);
}

sealed class FixedClock(DateOnly today) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
