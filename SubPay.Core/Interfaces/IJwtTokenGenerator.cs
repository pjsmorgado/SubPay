namespace SubPay.Core.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(string email);
}

