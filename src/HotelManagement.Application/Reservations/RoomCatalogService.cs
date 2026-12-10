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
    public async Task<IReadOnlyList<RoomDto>> ListRooms(CancellationToken ct = default) =>
        (await rooms.GetAll(ct)).Select(mapper.ToDto).ToArray();

    public async Task<RoomDto> GetRoom(Guid id, CancellationToken ct = default) =>
        mapper.ToDto(await rooms.GetById(id, ct) ?? throw new RoomNotFoundException());

    public async Task<RoomDto> AddRoom(string? number, string? type, int capacity, decimal pricePerNight,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<RoomType>(type, ignoreCase: true, out var roomType) || !Enum.IsDefined(roomType))
            throw new DomainRuleException($"Тип кімнати має бути одним із: {string.Join(", ", Enum.GetNames<RoomType>())}.");
        var room = new Room(new RoomNumber(number), roomType, capacity, new Money(pricePerNight));
        if (await rooms.ExistsWithNumber(room.Number, ct))
            throw new ConflictException($"Кімната з номером {room.Number} вже існує.");
        rooms.Add(room);
        await unitOfWork.Commit(ct);
        return mapper.ToDto(room);
    }
}
