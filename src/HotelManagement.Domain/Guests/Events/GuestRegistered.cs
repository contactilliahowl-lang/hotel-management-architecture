using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Guests.Events;

public sealed record GuestRegistered(Guid GuestId, string FullName, string Email) : IDomainEvent;
