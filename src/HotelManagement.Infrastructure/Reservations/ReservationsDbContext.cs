using HotelManagement.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Reservations;

public sealed class ReservationsDbContext(DbContextOptions<ReservationsDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var room = modelBuilder.Entity<Room>();
        room.HasKey(r => r.Id);
        room.Property(r => r.Id).ValueGeneratedNever();
        room.Ignore(r => r.DomainEvents);
        room.Property(r => r.Number).HasConversion(n => n.Value, v => new RoomNumber(v)).HasMaxLength(10);
        room.HasIndex(r => r.Number).IsUnique();
        room.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
        room.ComplexProperty(r => r.PricePerNight, price =>
        {
            price.Property(p => p.Amount).HasColumnName("PricePerNight");
            price.Property(p => p.Currency).HasColumnName("Currency").HasMaxLength(3);
        });
        room.Property(r => r.Version).IsConcurrencyToken();
        room.HasMany(r => r.Bookings).WithOne().HasForeignKey("RoomId").OnDelete(DeleteBehavior.Cascade);
        room.Navigation(r => r.Bookings).HasField("_bookings").UsePropertyAccessMode(PropertyAccessMode.Field);

        var booking = modelBuilder.Entity<Booking>();
        booking.HasKey(b => b.Id);
        booking.Property(b => b.Id).ValueGeneratedNever();
        booking.ComplexProperty(b => b.Period, period =>
        {
            period.Property(p => p.CheckIn).HasColumnName("CheckIn");
            period.Property(p => p.CheckOut).HasColumnName("CheckOut");
        });
        booking.ComplexProperty(b => b.TotalPrice, price =>
        {
            price.Property(p => p.Amount).HasColumnName("TotalPrice");
            price.Property(p => p.Currency).HasColumnName("Currency").HasMaxLength(3);
        });
        booking.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
        booking.HasIndex(b => b.GuestId);
    }
}
