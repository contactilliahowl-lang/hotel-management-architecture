using FluentValidation;
namespace HotelManagement.Application.Guests;

public static class GuestRules
{
    public static IRuleBuilderOptions<T, string?> ValidEmail<T>(this IRuleBuilder<T, string?> rule) => rule
        .NotEmpty().WithMessage("Вкажіть адресу електронної пошти.")
        .MaximumLength(254).WithMessage("Адреса електронної пошти задовга.")
        .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$").WithMessage("Некоректна адреса електронної пошти.");

    public static IRuleBuilderOptions<T, string?> ValidPhone<T>(this IRuleBuilder<T, string?> rule) => rule
        .Must(phone => string.IsNullOrWhiteSpace(phone)
            || (phone.Count(char.IsDigit) is >= 7 and <= 15
                && phone.All(c => char.IsDigit(c) || c is '+' or ' ' or '-' or '(' or ')')))
        .WithMessage("Некоректний номер телефону: 7-15 цифр, дозволені +, пробіл, дефіс і дужки.");
}

public sealed class RegisterGuestCommandValidator : AbstractValidator<RegisterGuestCommand>
{
    public RegisterGuestCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Вкажіть ім'я.")
            .MaximumLength(50).WithMessage("Ім'я має містити не більше 50 символів.");
        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Вкажіть прізвище.")
            .MaximumLength(50).WithMessage("Прізвище має містити не більше 50 символів.");
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Phone).ValidPhone();
    }
}

public sealed class UpdateGuestContactsCommandValidator : AbstractValidator<UpdateGuestContactsCommand>
{
    public UpdateGuestContactsCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Phone).ValidPhone();
    }
}
