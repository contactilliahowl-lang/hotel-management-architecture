namespace HotelManagement.Application.Guests;

/// <summary>
/// Опублікований контракт (Open Host Service) контексту Guest Registry для інших контекстів.
/// Віддає мінімальне "зведення" гостя, а не доменну сутність Guest.
/// </summary>
public interface IGuestDirectory
{
    Task<GuestSummary?> FindSummary(Guid guestId, CancellationToken ct);
}

/// <summary>Published language: стабільна форма даних, яку бачать інші контексти.</summary>
public sealed record GuestSummary(Guid GuestId, string DisplayName, string Email);
