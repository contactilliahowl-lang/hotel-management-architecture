namespace HotelManagement.Application.Reservations;

/// <summary>
/// Порт контексту Reservations: "що мені потрібно знати про гостя". Сформульований мовою
/// бронювання, а не Guest Registry. Реалізує адаптер (anti-corruption layer) в Infrastructure.
/// </summary>
public interface IGuestVerifier
{
    /// <returns>Ім'я для підтвердження бронювання або null, якщо гостя не зареєстровано.</returns>
    Task<string?> GetBookableGuestName(Guid guestId, CancellationToken ct);
}
