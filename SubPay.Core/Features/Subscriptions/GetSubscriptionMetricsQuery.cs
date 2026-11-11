using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record SubscriptionMetricsDto(int ActiveCount, int CancelledCount, decimal TotalActiveRevenue);
public record GetSubscriptionMetricsQuery : IRequest<SubscriptionMetricsDto>;

public class GetSubscriptionMetricsQueryHandler : IRequestHandler<GetSubscriptionMetricsQuery, SubscriptionMetricsDto>
{
    private readonly ISubscriptionReadRepository _repository;
    public GetSubscriptionMetricsQueryHandler(ISubscriptionReadRepository repository)
    {
        _repository = repository;
    }
    public async Task<SubscriptionMetricsDto> Handle(GetSubscriptionMetricsQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetMetricsAsync(cancellationToken);
    }
}
