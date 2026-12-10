using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Reservations;

/// <summary>Value Object: номер кімнати (1-10 символів: літери, цифри, дефіс).</summary>
public sealed record RoomNumber
{
    public string Value { get; }

    public RoomNumber(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalized) || normalized.Length > 10 ||
            !normalized.All(c => char.IsLetterOrDigit(c) || c == '-'))
            throw new DomainRuleException("Номер кімнати має містити 1-10 символів: літери, цифри або дефіс.");
        Value = normalized;
    }

    public override string ToString() => Value;
}
