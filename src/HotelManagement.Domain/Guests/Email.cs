using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Guests;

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
