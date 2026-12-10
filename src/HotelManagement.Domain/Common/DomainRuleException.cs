namespace HotelManagement.Domain.Common;

/// <summary>Порушення бізнес-правила (інваріанта). WebApi перетворює його на HTTP 400.</summary>
public sealed class DomainRuleException(string message) : Exception(message);
