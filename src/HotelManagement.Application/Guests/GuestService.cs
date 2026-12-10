using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

public sealed record GuestDto(Guid Id, string FirstName, string LastName, string Email, string? Phone);

public sealed class GuestNotFoundException() : NotFoundException("Гостя не знайдено.");

/// <summary>Сценарії контексту Guest Registry.</summary>
public sealed class GuestService(IGuestStore store, IEventBus events)
{
    public async Task<IReadOnlyList<GuestDto>> List(CancellationToken ct = default) =>
        (await store.List(ct)).Select(ToDto).ToArray();

    public async Task<GuestDto> Get(Guid id, CancellationToken ct = default) =>
        ToDto(await store.Find(id, ct) ?? throw new GuestNotFoundException());

    public async Task<GuestDto> Register(string? firstName, string? lastName, string? email, string? phone,
        CancellationToken ct = default)
    {
        var guest = new Guest(new FullName(firstName, lastName), new Email(email), phone);
        // Унікальність email - правило над множиною агрегатів, тому перевіряє сценарій (і унікальний індекс у БД).
        if (await store.EmailTaken(guest.Email, null, ct))
            throw new ConflictException("Гість із такою електронною поштою вже зареєстрований.");
        await store.Add(guest, ct);
        await store.Save(ct);
        await events.PublishDomainEventsAsync(guest, ct); // GuestRegistered
        return ToDto(guest);
    }

    public async Task<GuestDto> UpdateContacts(Guid id, string? email, string? phone, CancellationToken ct = default)
    {
        var guest = await store.Find(id, ct) ?? throw new GuestNotFoundException();
        var newEmail = new Email(email);
        if (await store.EmailTaken(newEmail, id, ct))
            throw new ConflictException("Гість із такою електронною поштою вже зареєстрований.");
        guest.UpdateContacts(newEmail, phone);
        await store.Save(ct);
        return ToDto(guest);
    }

    private static GuestDto ToDto(Guest g) => new(g.Id, g.Name.FirstName, g.Name.LastName, g.Email.Value, g.Phone);
}
