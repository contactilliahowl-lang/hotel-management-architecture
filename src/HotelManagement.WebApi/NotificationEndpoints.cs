using HotelManagement.Application.Notifications;
using HotelManagement.Application.Statistics;
namespace HotelManagement.WebApi;

public static class NotificationEndpoints
{
    public static void MapEventConsumerEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/notifications", (ISentNotifications sent, int? take) => sent.Recent(take ?? 20))
            .WithTags("Notifications");
        app.MapGet("/statistics/bookings", (IBookingStatisticsReader statistics, CancellationToken ct) =>
                statistics.GetSnapshot(ct))
            .WithTags("Statistics");
    }
}
