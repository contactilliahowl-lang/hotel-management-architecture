using HotelManagement.Application.Common;
using HotelManagement.Domain.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

/// <summary>
/// SRP: каталог кімнат - перегляд і додавання кімнат адміністратором.
/// Змінюється лише тоді, коли змінюються правила ведення номерного фонду.
/// </summary>
public sealed class RoomCatalogService(IRoomRepository rooms, IReservationsUnitOfWork unitOfWork, IRoomMapper mapper)
{
    public async Task<IReadOnlyList<RoomListItemDto>> ListRooms(CancellationToken ct = default) =>
        (await rooms.GetAll(ct)).Select(mapper.ToListItem).ToArray();

    public async Task<RoomDetailsDto> GetRoom(Guid id, CancellationToken ct = default) =>
        mapper.ToDetails(await rooms.GetById(id, ct) ?? throw new RoomNotFoundException());

    public async Task<RoomDetailsDto> AddRoom(AddRoomCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!Enum.TryParse<RoomType>(command.Type, ignoreCase: true, out var roomType) || !Enum.IsDefined(roomType))
            throw new DomainRuleException($"Тип кімнати має бути одним із: {string.Join(", ", Enum.GetNames<RoomType>())}.");
        var room = new Room(new RoomNumber(command.Number), roomType, command.Capacity, new Money(command.PricePerNight));
        if (await rooms.ExistsWithNumber(room.Number, ct))
            throw new ConflictException($"Кімната з номером {room.Number} вже існує.");
        rooms.Add(room);
        await unitOfWork.Commit(ct);
        return mapper.ToDetails(room);
    }
}
