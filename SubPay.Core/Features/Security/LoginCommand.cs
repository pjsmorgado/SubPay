
using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Security;

public record LoginCommand(string Email, String Password) : IRequest<string?>;

public class LoginCommandHandle : IRequestHandler<LoginCommand, string?>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public LoginCommandHandle(IJwtTokenGenerator jwtTokenGenerator)
    {
        _jwtTokenGenerator = jwtTokenGenerator;
    }
    public Task<string?> Handle(LoginCommand command, CancellationToken cancellation)
    {

        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password)) return Task.FromResult<string?>(null);



        if (command.Email == "paulo@subpay.com" && command.Password == "Senha123!")
        {
            var userMock = new User(
                name: "Paulo",
                email: command.Email,
                passwordHash: "hash_mock_aqui",
                passwordSalt: "salt_mock_aqui"
            );

            var token = _jwtTokenGenerator.GenerateToken(userMock);
            return Task.FromResult<string?>(token);
        }

        return Task.FromResult<string?>(null);
    }


}