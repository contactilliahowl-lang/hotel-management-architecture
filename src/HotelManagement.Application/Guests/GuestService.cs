using HotelManagement.Application.Common;
using HotelManagement.Application.Common.Events;
using HotelManagement.Domain.Guests;
namespace HotelManagement.Application.Guests;

public sealed class GuestNotFoundException() : NotFoundException("Гостя не знайдено.");

/// <summary>
/// Сценарії контексту Guest Registry. Приймають команди-DTO, повертають DTO;
/// доменний Guest живе лише всередині методу.
/// </summary>
public sealed class GuestService(IGuestRepository guests, IGuestRegistryUnitOfWork unitOfWork, IEventBus events,
    IGuestMapper mapper)
{
    public async Task<IReadOnlyList<GuestListItemDto>> List(CancellationToken ct = default) =>
        (await guests.GetAll(ct)).Select(mapper.ToListItem).ToArray();

    public async Task<GuestDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.ToDetails(await guests.GetById(id, ct) ?? throw new GuestNotFoundException());

    public async Task<GuestDetailsDto> Register(RegisterGuestCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var guest = new Guest(new FullName(command.FirstName, command.LastName), new Email(command.Email), command.Phone);
        // Унікальність email - правило над множиною агрегатів, тому перевіряє сценарій (і унікальний індекс у БД).
        if (await guests.ExistsWithEmail(guest.Email, null, ct))
            throw new ConflictException("Гість із такою електронною поштою вже зареєстрований.");
        guests.Add(guest);
        await unitOfWork.Commit(ct);
        await events.PublishDomainEventsAsync(guest, ct); // GuestRegistered
        return mapper.ToDetails(guest);
    }

    public async Task<GuestDetailsDto> UpdateContacts(Guid id, UpdateGuestContactsCommand command,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var guest = await guests.GetById(id, ct) ?? throw new GuestNotFoundException();
        var newEmail = new Email(command.Email);
        if (await guests.ExistsWithEmail(newEmail, id, ct))
            throw new ConflictException("Гість із такою електронною поштою вже зареєстрований.");
        guest.UpdateContacts(newEmail, command.Phone);
        await unitOfWork.Commit(ct);
        return mapper.ToDetails(guest);
    }
}
