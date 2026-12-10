namespace HotelManagement.Application.Common;

public abstract class NotFoundException(string message) : Exception(message);

public sealed class ApplicationRuleException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);
