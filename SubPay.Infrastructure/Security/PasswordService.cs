using SubPay.Core.Interfaces;
using System.Security.Cryptography;

namespace SubPay.Infraestructure.Security;

public class PasswordService : IPasswordService
{
    private const int SaltSize = 32; // 256 bits de puro ruído aleatório
    private const int KeySize = 64;  // 512 bits para o tamanho do Hash final
    private const int Iterations = 350000; // Fator de custo computacional ideal para 2026

    public (string Hash, string Salt) GenerateHash(string password)
    {
        // 1. Gerar um Salt criptograficamente forte e único por utilizador
        byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSize);

        // 2. Esticar a password juntamente com o Salt usando PBKDF2 + SHA512
        using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, Iterations, HashAlgorithmName.SHA512);
        byte[] hashBytes = pbkdf2.GetBytes(KeySize);

        // 3. Converter os bytes em strings legíveis (Base64) para guardar no Docker
        string saltString = Convert.ToBase64String(saltBytes);
        string hashString = Convert.ToBase64String(hashBytes);

        return (hashString, saltString);
    }

    public bool VerifyPassword(string password, string hashedPassword, string salt)
    {
        // 1. Reconverter as strings da base de dados de volta para arrays de bytes
        byte[] saltBytes = Convert.FromBase64String(salt);
        byte[] originalHashBytes = Convert.FromBase64String(hashedPassword);

        // 2. Aplicar exatamente o mesmo algoritmo e número de iterações sobre a password digitada
        using var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, Iterations, HashAlgorithmName.SHA512);
        byte[] newHashBytes = pbkdf2.GetBytes(KeySize);

        // 3. Comparação à prova de ataques de temporização (Timing Attacks)
        return CryptographicOperations.FixedTimeEquals(originalHashBytes, newHashBytes);
    }
}
