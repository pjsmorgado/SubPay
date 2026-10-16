
using MediatR;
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
    public async Task<string?> Handle(LoginCommand command, CancellationToken cancellation)
    {

        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password)) return null;

        if (command.Email == "paulo@subpay.com" && command.Password == "Senha123!")
            return _jwtTokenGenerator.GenerateToken(command.Email);


        return null;
    }


}