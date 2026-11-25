using SubPay.Core.Entities;

namespace SubPay.Core.Interfaces;

public interface ISubscriptionRepository
{
    Task<Guid> AddAsync(Subscription subscription, CancellationToken cancellationToken);

    Task<Subscription?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken);

    Task<IReadOnlyList<Subscription>> GetOverdueSubscriptionsAsync(CancellationToken cancellationToken);


}
