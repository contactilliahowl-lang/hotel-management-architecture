using HotelManagement.Domain.Common;
using HotelManagement.Domain.Guests.Events;
namespace HotelManagement.Domain.Guests;

/// <summary>
/// Корінь агрегату контексту Guest Registry: профіль і контакти гостя.
/// Нічого не знає про кімнати чи бронювання - це інший bounded context.
/// </summary>
public sealed class Guest : AggregateRoot
{
    public FullName Name { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public string? Phone { get; private set; }

    private Guest() { } // Для EF Core.

    public Guest(FullName name, Email email, string? phone)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(email);
        Name = name;
        Email = email;
        Phone = NormalizePhone(phone);
        Raise(new GuestRegistered(Id, Name.ToString(), Email.Value));
    }

    public void UpdateContacts(Email email, string? phone)
    {
        ArgumentNullException.ThrowIfNull(email);
        Email = email;
        Phone = NormalizePhone(phone);
    }

    private static string? NormalizePhone(string? phone)
    {
        var normalized = phone?.Trim();
        if (string.IsNullOrEmpty(normalized)) return null;
        var digits = normalized.Count(char.IsDigit);
        if (digits is < 7 or > 15 || normalized.Any(c => !(char.IsDigit(c) || c is '+' or ' ' or '-' or '(' or ')')))
            throw new DomainRuleException("Некоректний номер телефону.");
        return normalized;
    }
}
