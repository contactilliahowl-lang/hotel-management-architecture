using FluentValidation;
using HotelManagement.Application.Common;
using HotelManagement.Domain.Reservations;
namespace HotelManagement.Application.Reservations;

public interface IStayDates
{
    DateOnly CheckIn { get; }
    DateOnly CheckOut { get; }
}

public sealed class StayDatesValidator : AbstractValidator<IStayDates>
{
    public const int BookingHorizonDays = 365;

    public StayDatesValidator(TimeProvider clock)
    {
        RuleFor(x => x.CheckIn)
            .NotEmpty().WithMessage("Вкажіть дату заїзду.")
            .Must(d => d >= clock.Today()).WithMessage("Дата заїзду не може бути в минулому.")
            .Must(d => d <= clock.Today().AddDays(BookingHorizonDays))
            .WithMessage($"Бронювання відкрите не більше ніж на {BookingHorizonDays} днів уперед.");
        RuleFor(x => x.CheckOut)
            .NotEmpty().WithMessage("Вкажіть дату виїзду.")
            .GreaterThan(x => x.CheckIn).WithMessage("Дата виїзду має бути пізнішою за дату заїзду.")
            .Must((x, checkOut) => checkOut.DayNumber - x.CheckIn.DayNumber <= StayPeriod.MaxNights)
            .WithMessage($"Тривалість проживання не може перевищувати {StayPeriod.MaxNights} ночей.");
    }
}

public sealed class BookRoomCommandValidator : AbstractValidator<BookRoomCommand>
{
    public BookRoomCommandValidator(TimeProvider clock, IGuestVerifier guests)
    {
        Include(new StayDatesValidator(clock));
        RuleFor(x => x.GuestsCount)
            .InclusiveBetween(1, Room.MaxCapacity).WithMessage($"Кількість гостей має бути від 1 до {Room.MaxCapacity}.");
        RuleFor(x => x.GuestId)
            .NotEmpty().WithMessage("Вкажіть ідентифікатор гостя.")
            // правило з доступом до даних: гість має бути зареєстрований
            .MustAsync(async (id, ct) => await guests.GetBookableGuestName(id, ct) is not null)
            .WithMessage("Гостя не зареєстровано в реєстрі гостей.");
    }
}

public sealed class FindAvailableRoomsQueryValidator : AbstractValidator<FindAvailableRoomsQuery>
{
    public FindAvailableRoomsQueryValidator(TimeProvider clock)
    {
        Include(new StayDatesValidator(clock));
        RuleFor(x => x.Guests)
            .InclusiveBetween(1, Room.MaxCapacity).When(x => x.Guests.HasValue)
            .WithMessage($"Кількість гостей має бути від 1 до {Room.MaxCapacity}.");
    }
}

public sealed class MoveBookingCommandValidator : AbstractValidator<MoveBookingCommand>
{
    public MoveBookingCommandValidator()
    {
        RuleFor(x => x.TargetRoomId).NotEmpty().WithMessage("Вкажіть кімнату, у яку переноситься бронювання.");
    }
}

public sealed class AddRoomCommandValidator : AbstractValidator<AddRoomCommand>
{
    public const decimal MaxPricePerNight = 100_000m;

    public AddRoomCommandValidator()
    {
        RuleFor(x => x.Number)
            .NotEmpty().WithMessage("Вкажіть номер кімнати.")
            .MaximumLength(10).WithMessage("Номер кімнати має містити не більше 10 символів.")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("Номер кімнати може містити лише латинські літери, цифри та дефіс.");
        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("Вкажіть тип кімнати.")
            .IsEnumName(typeof(RoomType), caseSensitive: false)
            .WithMessage($"Тип кімнати має бути одним із: {string.Join(", ", Enum.GetNames<RoomType>())}.");
        RuleFor(x => x.Capacity)
            .InclusiveBetween(1, Room.MaxCapacity).WithMessage($"Місткість кімнати має бути від 1 до {Room.MaxCapacity} осіб.");
        RuleFor(x => x.PricePerNight)
            .GreaterThan(0).WithMessage("Ціна за ніч має бути більшою за нуль.")
            .LessThanOrEqualTo(MaxPricePerNight).WithMessage($"Ціна за ніч не може перевищувати {MaxPricePerNight:0} грн.")
            .PrecisionScale(10, 2, ignoreTrailingZeros: true).WithMessage("Ціна має містити не більше 2 знаків після коми.");
        RuleFor(x => x.Capacity)
            .GreaterThanOrEqualTo(2).When(x => string.Equals(x.Type, nameof(RoomType.Suite), StringComparison.OrdinalIgnoreCase))
            .WithMessage("Люкс (Suite) має бути розрахований щонайменше на 2 гостей.");
    }
}
