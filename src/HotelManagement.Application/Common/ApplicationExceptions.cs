namespace HotelManagement.Application.Common;

/// <summary>Запитаний ресурс відсутній. WebApi повертає HTTP 404.</summary>
public abstract class NotFoundException(string message) : Exception(message);

/// <summary>Порушення правила прикладного рівня (напр., посилання на неіснуючий об'єкт). HTTP 400.</summary>
public sealed class ApplicationRuleException(string message) : Exception(message);

/// <summary>Конфлікт: дані змінилися одночасно або порушено унікальність. HTTP 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
