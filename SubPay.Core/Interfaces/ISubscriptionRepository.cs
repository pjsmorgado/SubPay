using SubPay.Core.Common;
using SubPay.Core.Entities;
using SubPay.Core.Features.Subscriptions;

namespace SubPay.Core.Interfaces;

public interface ISubscriptionRepository
{
    Task<Guid> AddAsync(Subscription subscription, CancellationToken cancellationToken);

    // [ADICIONAR ISTO]: O contrato para ir buscar todas as subscrições da base de dados
    Task<PagedResult<SubscriptionSummaryDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);

    Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Subscription?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken);


}
