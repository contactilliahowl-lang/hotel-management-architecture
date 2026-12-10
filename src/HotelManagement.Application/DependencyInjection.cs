using FluentValidation;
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
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GuestService>();
        services.AddScoped<IGuestDirectory, GuestDirectory>();
        services.AddTransient<IGuestMapper, GuestMapper>();
        services.AddScoped<RoomCatalogService>();
        services.AddScoped<RoomAvailabilityService>();
        services.AddScoped<BookingService>();
        services.AddTransient<IRoomMapper, RoomMapper>();

        services.AddValidatorsFromAssemblyContaining<BookRoomCommandValidator>(ServiceLifetime.Scoped);
        // для кожного поля лише перша помилка
        ValidatorOptions.Global.DefaultRuleLevelCascadeMode = CascadeMode.Stop;

        services.AddScoped<IEventHandler<GuestRegistered>, SendWelcomeMessage>();
        services.AddScoped<IEventHandler<RoomBooked>, SendBookingConfirmation>();
        services.AddScoped<IEventHandler<BookingCancelled>, SendCancellationNotice>();
        services.AddScoped<IEventHandler<RoomBooked>, CountBookingInStatistics>();
        services.AddScoped<IEventHandler<BookingCancelled>, CountCancellationInStatistics>();
        return services;
    }
}
