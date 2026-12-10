using HotelManagement.Domain.Common;
namespace HotelManagement.Domain.Guests;

/// <summary>Value Object: ім'я та прізвище гостя (кожне 1-50 символів).</summary>
public sealed record FullName
{
    public string FirstName { get; }
    public string LastName { get; }

    public FullName(string? firstName, string? lastName)
    {
        FirstName = Normalize(firstName, "Ім'я");
        LastName = Normalize(lastName, "Прізвище");
    }

    private static string Normalize(string? value, string field)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized) || normalized.Length > 50)
            throw new DomainRuleException($"{field} має містити від 1 до 50 символів.");
        return normalized;
    }

    public override string ToString() => $"{FirstName} {LastName}";
}
