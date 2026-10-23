using SubPay.Core.Entities;

namespace SubPay.Core.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}

