using MediatR;
using SubPay.Core.Events;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record ActivateSubscriptionCommand(Guid id) : IRequest<bool>;
public class ActivateSubscriptionCommandHandler : IRequestHandler<ActivateSubscriptionCommand, bool>
{
    private readonly ISubscriptionRepository _subscription;
    private readonly ICacheService _cacheService;
    private readonly IEventBus _eventBus;

    public ActivateSubscriptionCommandHandler(ISubscriptionRepository subscription, ICacheService cacheService, IEventBus eventBus)
    {
        _subscription = subscription;
        _cacheService = cacheService;
        _eventBus = eventBus;
    }

    public async Task<bool> Handle(ActivateSubscriptionCommand request, CancellationToken cancellationToken)
    {

        var subscription = await _subscription.GetForUpdateAsync(request.id, cancellationToken);

        if (subscription == null) return false;

        subscription.Activate();

        await _subscription.SaveChangesAsync(cancellationToken);

        // "Apaga a chave 'metrics' do Redis agora mesmo!"
        await _cacheService.RemoveAsync("metrics", cancellationToken);

        // 1. Montamos o envelope com os dados estritamente necessários para a Faturação
        var integrationEvent = new SubscriptionActivatedIntegrationEvent(
            Guid.NewGuid(),
            subscription.Id,
            subscription.CustomerName,
            subscription.Email,
            subscription.Amount,
            subscription.Currency,
            subscription.PlanType,
            DateTime.UtcNow
        );

        // 2. Disparamos para o RabbitMQ!
        await _eventBus.PublishAsync(integrationEvent, cancellationToken: cancellationToken);

        return true;
    }

}
