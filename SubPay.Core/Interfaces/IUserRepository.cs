using SubPay.Core.Entities;

namespace SubPay.Core.Interfaces;

public interface IUserRepository
{

    Task AddAsync(User user, CancellationToken cancellation);

    Task<bool> ExistByEmailAsync(string email, CancellationToken cancellation);

    Task SaveContextAsync(CancellationToken cancellation);

}
