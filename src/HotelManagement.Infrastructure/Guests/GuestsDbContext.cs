using HotelManagement.Domain.Guests;
using Microsoft.EntityFrameworkCore;
namespace HotelManagement.Infrastructure.Guests;

/// <summary>Модель збереження контексту Guest Registry. Власна БД - контекст володіє своїми даними.</summary>
public sealed class GuestsDbContext(DbContextOptions<GuestsDbContext> options) : DbContext(options)
{
    public DbSet<Guest> Guests => Set<Guest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var guest = modelBuilder.Entity<Guest>();
        guest.HasKey(g => g.Id);
        guest.Property(g => g.Id).ValueGeneratedNever();
        guest.Ignore(g => g.DomainEvents); // Події - не стан агрегату, у БД не зберігаються.
        guest.ComplexProperty(g => g.Name, name =>
        {
            name.Property(n => n.FirstName).HasColumnName("FirstName").HasMaxLength(50);
            name.Property(n => n.LastName).HasColumnName("LastName").HasMaxLength(50);
        });
        guest.Property(g => g.Email).HasConversion(e => e.Value, v => new Email(v)).HasMaxLength(254);
        guest.HasIndex(g => g.Email).IsUnique();
        guest.Property(g => g.Phone).HasMaxLength(30);
    }
}
