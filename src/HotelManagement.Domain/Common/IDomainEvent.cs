namespace HotelManagement.Domain.Common;

/// <summary>
/// Доменна подія - факт, що вже стався в предметній області (назва в минулому часі).
/// Містить лише дані про факт і не знає, хто й як на нього реагуватиме.
/// </summary>
public interface IDomainEvent;
