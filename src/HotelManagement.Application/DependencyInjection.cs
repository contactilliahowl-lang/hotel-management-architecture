using HotelManagement.Application.Common.Events;
using HotelManagement.Application.Guests;
using HotelManagement.Application.Notifications;
using HotelManagement.Application.Reservations;
using HotelManagement.Application.Statistics;
using HotelManagement.Domain.Guests.Events;
using HotelManagement.Domain.Reservations.Events;
using Microsoft.Extensions.DependencyInjection;
namespace HotelManagement.Application;

public static class DependencyInjection
{
    /// <summary>Реєструє сценарії та обробники подій. Викликається з composition root (WebApi).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Guest Registry
        services.AddScoped<GuestService>();
        services.AddScoped<IGuestDirectory, GuestDirectory>();
        services.AddTransient<IGuestMapper, GuestMapper>(); // мапінг Guest > DTO, без стану
        // Reservations: окремий сервіс на кожну відповідальність (SRP)
        services.AddScoped<RoomCatalogService>();
        services.AddScoped<RoomAvailabilityService>();
        services.AddScoped<BookingService>();
        services.AddTransient<IRoomMapper, RoomMapper>(); // без стану - новий екземпляр щоразу

        // Споживачі подій. Щоб додати нову реакцію, достатньо зареєструвати ще один обробник -
        // код BookingService і GuestService (ініціаторів подій) не змінюється.
        services.AddScoped<IEventHandler<GuestRegistered>, SendWelcomeMessage>();
        services.AddScoped<IEventHandler<RoomBooked>, SendBookingConfirmation>();
        services.AddScoped<IEventHandler<BookingCancelled>, SendCancellationNotice>();
        services.AddScoped<IEventHandler<RoomBooked>, CountBookingInStatistics>();
        services.AddScoped<IEventHandler<BookingCancelled>, CountCancellationInStatistics>();
        return services;
    }
}
