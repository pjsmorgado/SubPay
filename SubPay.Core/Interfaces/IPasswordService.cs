
namespace SubPay.Core.Interfaces;

public interface IPasswordService
{
    // Recebe a password limpa e devolve um par de strings (Hash e Salt) gerados
    (string Hash, string Salt) GenerateHash(string password);

    // Recebe a password digitada e compara com o Hash e Salt guardados na base de dados
    bool VerifyPassword(string password, string hashedPassword, string salt);
}
