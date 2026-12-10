using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Guests;

/// <summary>Value Object: адреса електронної пошти, нормалізована до нижнього регістру.</summary>
public sealed record Email
{
    public string Value { get; }

    public Email(string? value)
    {
        var normalized = value?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized) || normalized.Length > 254 || !IsWellFormed(normalized))
            throw new DomainRuleException("Некоректна адреса електронної пошти.");
        Value = normalized;
    }

    // Проста перевірка без залежностей: один '@', непорожні локальна частина й домен з крапкою.
    private static bool IsWellFormed(string s)
    {
        var at = s.IndexOf('@');
        if (at <= 0 || at != s.LastIndexOf('@') || s.Any(char.IsWhiteSpace)) return false;
        var domain = s[(at + 1)..];
        var dot = domain.LastIndexOf('.');
        return dot > 0 && dot < domain.Length - 2;
    }

    public override string ToString() => Value;
}
