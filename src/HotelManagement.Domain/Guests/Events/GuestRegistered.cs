using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Guests.Events;

/// <summary>У реєстрі з'явився новий гість.</summary>
public sealed record GuestRegistered(Guid GuestId, string FullName, string Email) : IDomainEvent;
