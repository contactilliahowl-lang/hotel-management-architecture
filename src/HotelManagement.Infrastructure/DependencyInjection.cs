using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Notifications;
using HotelManagement.Application.Reservations;
using HotelManagement.Application.Statistics;
using HotelManagement.Domain.Common;
using HotelManagement.Infrastructure.Events;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Integration;
using HotelManagement.Infrastructure.Notifications;
using HotelManagement.Infrastructure.Persistence;
using HotelManagement.Infrastructure.Reservations;
using HotelManagement.Infrastructure.Statistics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace HotelManagement.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Реєструє реалізації контрактів Application. Викликається з composition root (WebApi).
    /// Життєві цикли:
    ///   Scoped    - усе, що працює з DbContext (один екземпляр на HTTP-запит), і все, що від цього залежить;
    ///   Singleton - спільний стан між запитами (канал повідомлень, статистика), потокобезпечний.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, Action<StorageOptions> configure)
    {
        services.AddOptions<StorageOptions>().Configure(configure)
            .Validate(o => Directory.Exists(o.DataDirectory), "StorageOptions.DataDirectory must be an existing folder.")
            .ValidateOnStart();

        // EF Core: DbContext - Scoped (одиниця роботи на запит).
        services.AddDbContext<GuestsDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IOptions<StorageOptions>>().Value.ConnectionString("guests.db")));
        services.AddDbContext<ReservationsDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IOptions<StorageOptions>>().Value.ConnectionString("reservations.db")));
        services.AddScoped<DatabaseInitializer>();

        // Repository та Unit of Work - Scoped: у межах запиту репозиторії і Unit of Work контексту
        // працюють з одним DbContext, тому Commit фіксує всі зміни операції однією транзакцією.
        services.AddScoped<IGuestRepository, GuestRepository>();
        services.AddScoped<IGuestRegistryUnitOfWork, GuestRegistryUnitOfWork>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IReservationsUnitOfWork, ReservationsUnitOfWork>();
        services.AddScoped<IGuestVerifier, GuestVerifierAdapter>();

        // Шина подій: по диспетчеру на кожен тип доменної події. Scoped, бо обробники залежать від
        // Scoped-репозиторіїв: Singleton-шина "захопила" б їх назавжди (captive dependency).
        services.AddScoped<IEventBus, InProcessEventBus>();
        foreach (var eventType in typeof(IDomainEvent).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t)))
            services.AddScoped(typeof(IEventDispatcher), typeof(EventDispatcher<>).MakeGenericType(eventType));

        // Singleton: один екземпляр за двома контрактами (канал повідомлень, статистика).
        services.AddSingleton<InMemoryNotificationChannel>();
        services.AddSingleton<INotificationSender>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());
        services.AddSingleton<ISentNotifications>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());
        services.AddSingleton<InMemoryBookingStatistics>();
        services.AddSingleton<IBookingStatisticsWriter>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        services.AddSingleton<IBookingStatisticsReader>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        return services;
    }
}
