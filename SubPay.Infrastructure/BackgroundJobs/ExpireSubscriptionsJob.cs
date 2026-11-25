using Microsoft.Extensions.Logging;
using Quartz;
using SubPay.Core.Interfaces;

namespace SubPay.Infrastructure.BackgroundJobs;

[DisallowConcurrentExecution]
public class ExpireSubscriptionsJob : IJob
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<ExpireSubscriptionsJob> _logger;

    public ExpireSubscriptionsJob(
        ISubscriptionRepository subscriptionRepository,
        ICacheService cacheService,
        ILogger<ExpireSubscriptionsJob> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Robô Quartz: A verificar subscrições caducadas...");

        // 1. Procura as subscrições vencidas
        var overdueSubscriptions = await _subscriptionRepository.GetOverdueSubscriptionsAsync(context.CancellationToken);

        if (!overdueSubscriptions.Any())
        {
            _logger.LogInformation("Robô Quartz: Nenhuma subscrição pendente de expiração.");
            return;
        }

        // 2. Executa a regra rica de domínio para cada uma
        foreach (var subscription in overdueSubscriptions)
        {
            subscription.Expire();
            _logger.LogInformation("Subscrição {SubscriptionId} do cliente {CustomerName} foi expirada.", subscription.Id, subscription.CustomerName);
        }

        // 3. Persiste no SQL Server
        await _subscriptionRepository.SaveChangesAsync(context.CancellationToken);

        // 4. Invalida a cache do Redis porque as métricas mudaram!
        await _cacheService.RemoveAsync("metrics", context.CancellationToken);

        _logger.LogInformation("Robô Quartz: {Count} subscrições expiradas com sucesso.", overdueSubscriptions.Count);
    }
}