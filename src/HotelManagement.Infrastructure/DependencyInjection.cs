using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Notifications;
using HotelManagement.Application.Reservations;
using HotelManagement.Application.Statistics;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Guests;
using HotelManagement.Domain.Reservations;
using HotelManagement.Infrastructure.Events;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Integration;
using HotelManagement.Infrastructure.Notifications;
using HotelManagement.Infrastructure.Reservations;
using HotelManagement.Infrastructure.Statistics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace HotelManagement.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Реєструє реалізації контрактів Application. Викликається з composition root (WebApi).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string dataDirectory)
    {
        services.AddDbContext<GuestsDbContext>(o =>
            o.UseSqlite($"Data Source={Path.Combine(dataDirectory, "guests.db")}"));
        services.AddDbContext<ReservationsDbContext>(o =>
            o.UseSqlite($"Data Source={Path.Combine(dataDirectory, "reservations.db")}"));

        services.AddScoped<IGuestStore, SqliteGuestStore>();
        services.AddScoped<IRoomStore, SqliteRoomStore>();
        services.AddScoped<IGuestVerifier, GuestVerifierAdapter>();

        // Event-Driven: шина подій та канал повідомлень (один екземпляр - два контракти).
        services.AddScoped<IEventBus, InProcessEventBus>();
        services.AddSingleton<InMemoryNotificationChannel>();
        services.AddSingleton<INotificationSender>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());
        services.AddSingleton<ISentNotifications>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());

        // Статистика: одна реалізація за двома вузькими контрактами (ISP + DIP).
        services.AddSingleton<InMemoryBookingStatistics>();
        services.AddSingleton<IBookingStatisticsWriter>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        services.AddSingleton<IBookingStatisticsReader>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        return services;
    }

    /// <summary>Створює схеми БД і початкові дані для демонстрації.</summary>
    public static void InitializeDatabases(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var guests = scope.ServiceProvider.GetRequiredService<GuestsDbContext>();
        var reservations = scope.ServiceProvider.GetRequiredService<ReservationsDbContext>();
        guests.Database.EnsureCreated();
        reservations.Database.EnsureCreated();

        if (!guests.Guests.Any())
        {
            guests.Guests.Add(new Guest(new FullName("Олена", "Коваленко"), new Email("olena@example.com"), "+380501112233"));
            guests.SaveChanges();
        }
        if (!reservations.Rooms.Any())
        {
            reservations.Rooms.AddRange(
                new Room(new RoomNumber("101"), RoomType.Single, 1, new Money(1200)),
                new Room(new RoomNumber("102"), RoomType.Double, 2, new Money(1800)),
                new Room(new RoomNumber("201"), RoomType.Suite, 4, new Money(3500)));
            reservations.SaveChanges();
        }
    }
}
