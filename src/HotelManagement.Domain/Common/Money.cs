namespace HotelManagement.Domain.Common;

/// <summary>Value Object: невід'ємна сума у валюті готелю. Рівність - за значенням.</summary>
public sealed record Money
{
    public const string DefaultCurrency = "UAH";

    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = DefaultCurrency)
    {
        if (amount < 0)
            throw new DomainRuleException("Сума не може бути від'ємною.");
        var code = currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || code.Length != 3)
            throw new DomainRuleException("Код валюти має складатися з 3 літер.");
        Amount = decimal.Round(amount, 2);
        Currency = code;
    }

    public Money Multiply(int factor) => new(Amount * factor, Currency);

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
