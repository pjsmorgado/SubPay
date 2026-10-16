using SubPay.Core.Entities;

namespace SubPay.Core.Interfaces;

public interface ISubscriptionRepository
{
    Task<Guid> AddAsync(Subscription subscription, CancellationToken cancellationToken);

    // [ADICIONAR ISTO]: O contrato para ir buscar todas as subscrições da base de dados
    Task<IEnumerable<Subscription>> GetAllAsync(CancellationToken cancellationToken);

    Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Subscription?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken);


}
