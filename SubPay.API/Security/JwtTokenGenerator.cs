using Microsoft.IdentityModel.Tokens;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SubPay.API.Security;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(User user)
    {
        // 1. Lemos a mesma chave secreta que o Program.cs usa para validar
        var secretKey = _configuration["JwtSettings:Secret"]
                ?? throw new InvalidOperationException("A chave JWT Secret não foi configurada.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // 2. Os Claims são as "afirmações" ou dados que vão embutidos dentro do Token (Payload)
        var claims = new[]
        {
            new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email, user.Email),
            new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // ID único do Token
            new Claim(ClaimTypes.Role, user.Role)
        };

        // 3. O construtor do Token Criptográfico (Expira em 1 hora e usa TimeSpan.Zero para o relógio)
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds
        );

        // 4. Transformamos o objeto token na string final gigante (o hash JWT)
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

}
