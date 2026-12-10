using HotelManagement.Domain.Common;
using HotelManagement.Domain.Guests;
using HotelManagement.Domain.Reservations;
using HotelManagement.Infrastructure.Guests;
using HotelManagement.Infrastructure.Reservations;
namespace HotelManagement.Infrastructure;

/// <summary>
/// Створює схеми БД і початкові дані. Контексти БД отримує через конструктор (Scoped).
/// Раніше це був статичний метод, який сам діставав DbContext з IServiceProvider.
/// </summary>
public sealed class DatabaseInitializer(GuestsDbContext guests, ReservationsDbContext reservations)
{
    public void Initialize()
    {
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
