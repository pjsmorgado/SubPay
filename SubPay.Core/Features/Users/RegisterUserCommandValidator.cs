using FluentValidation;
using SubPay.Core.Features.Users.Commands;

namespace SubPay.Core.Features.Users;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("O nome do utilizador não pode ser vazio.")
            .MaximumLength(100).WithMessage("O nome do utilizador não pode ter mais de 100 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("O e-mail do utilizador não pode ser vazio.")
            .EmailAddress().WithMessage("O e-mail do utilizador não é válido.")
            .MaximumLength(150).WithMessage("O e-mail do utilizador não pode ter mais de 150 caracteres.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("A password do utilizador não pode ser vazia.")
            .MinimumLength(8).WithMessage("A password do utilizador deve ter pelo menos 8 caracteres.")
            .MaximumLength(100).WithMessage("A password do utilizador não pode ter mais de 100 caracteres.");


    }
}