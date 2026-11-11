using SubPay.Core.Common;
using SubPay.Core.Features.Subscriptions;

namespace SubPay.Core.Interfaces;

public interface ISubscriptionReadRepository
{
    Task<PagedResult<SubscriptionSummaryDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken cancellationToken);

    Task<SubscriptionSummaryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<SubscriptionMetricsDto> GetMetricsAsync(CancellationToken cancellationToken);
}
