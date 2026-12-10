using HotelManagement.Application.Common;
namespace HotelManagement.Application.Reservations;

public sealed class RoomNotFoundException() : NotFoundException("Кімнату не знайдено.");
