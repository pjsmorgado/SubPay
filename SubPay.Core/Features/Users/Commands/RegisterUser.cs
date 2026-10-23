using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Users.Commands;

public record RegisterUserCommand(string Name, string Email, string Password) : IRequest<Guid>;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Guid>
{
    private readonly IPasswordService _passwordService;
    private readonly IUserRepository _userRepository;

    public RegisterUserCommandHandler(IPasswordService passwordService, IUserRepository userIRepository)
    {
        _passwordService = passwordService;
        _userRepository = userIRepository;
    }

    public async Task<Guid> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        if (request == null) throw new ArgumentNullException(nameof(request), "O comando RegisterUserCommand não pode ser nulo.");

        var emailExists = await _userRepository.ExistByEmailAsync(request.Email, cancellationToken);

        if (emailExists) throw new InvalidOperationException("Este e-mail já se encontra registado no SubPay.");

        var (hash, salt) = _passwordService.GenerateHash(request.Password);

        User user = new(request.Name, request.Email, hash, salt);

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveContextAsync(cancellationToken);


        return user.Id;
    }
}