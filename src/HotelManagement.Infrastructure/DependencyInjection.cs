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
using HotelManagement.Infrastructure.Reservations;
using HotelManagement.Infrastructure.Statistics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace HotelManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, Action<StorageOptions> configure)
    {
        services.AddOptions<StorageOptions>().Configure(configure)
            .Validate(o => Directory.Exists(o.DataDirectory), "StorageOptions.DataDirectory must be an existing folder.")
            .ValidateOnStart();

        services.AddDbContext<GuestsDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IOptions<StorageOptions>>().Value.ConnectionString("guests.db")));
        services.AddDbContext<ReservationsDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IOptions<StorageOptions>>().Value.ConnectionString("reservations.db")));
        services.AddScoped<DatabaseInitializer>();

        services.AddScoped<IGuestRepository, GuestRepository>();
        services.AddScoped<IGuestRegistryUnitOfWork, GuestRegistryUnitOfWork>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IReservationsUnitOfWork, ReservationsUnitOfWork>();
        services.AddScoped<IGuestVerifier, GuestVerifierAdapter>();

        // Scoped, бо обробники подій залежать від Scoped-репозиторіїв
        services.AddScoped<IEventBus, InProcessEventBus>();
        foreach (var eventType in typeof(IDomainEvent).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t)))
            services.AddScoped(typeof(IEventDispatcher), typeof(EventDispatcher<>).MakeGenericType(eventType));

        services.AddSingleton<InMemoryNotificationChannel>();
        services.AddSingleton<INotificationSender>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());
        services.AddSingleton<ISentNotifications>(sp => sp.GetRequiredService<InMemoryNotificationChannel>());
        services.AddSingleton<InMemoryBookingStatistics>();
        services.AddSingleton<IBookingStatisticsWriter>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        services.AddSingleton<IBookingStatisticsReader>(sp => sp.GetRequiredService<InMemoryBookingStatistics>());
        return services;
    }
}
