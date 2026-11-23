using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record SubscriptionMetricsDto(int ActiveCount, int CancelledCount, decimal TotalActiveRevenue);
public record GetSubscriptionMetricsQuery : IRequest<SubscriptionMetricsDto>;

public class GetSubscriptionMetricsQueryHandler : IRequestHandler<GetSubscriptionMetricsQuery, SubscriptionMetricsDto>
{
    private readonly ISubscriptionReadRepository _repository;
    private readonly ICacheService _cacheService;
    private const string CacheKey = "metrics";
    public GetSubscriptionMetricsQueryHandler(ISubscriptionReadRepository repository, ICacheService cacheService)
    {
        _repository = repository;
        _cacheService = cacheService;
    }
    public async Task<SubscriptionMetricsDto> Handle(GetSubscriptionMetricsQuery request, CancellationToken cancellationToken)
    {
        // 1. Tenta ir buscar os dados à cache
        var cachedMetrics = await _cacheService.GetAsync<SubscriptionMetricsDto>(CacheKey, cancellationToken);
        if (cachedMetrics != null)
        {
            return cachedMetrics;
        }

        // 2. Se não houver dados na cache, busca do repositório
        var metrics = await _repository.GetMetricsAsync(cancellationToken);

        // 3. Armazena os dados na cache para futuras consultas
        await _cacheService.SetAsync(CacheKey, metrics, TimeSpan.FromMinutes(2), cancellationToken);

        return metrics;
    }
}
