using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record ActivateSubscriptionCommand(Guid id) : IRequest<bool>;
public class ActivateSubscriptionCommandHandler : IRequestHandler<ActivateSubscriptionCommand, bool>
{
    private readonly ISubscriptionRepository _subscription;
    private readonly ICacheService _cacheService;

    public ActivateSubscriptionCommandHandler(ISubscriptionRepository subscription, ICacheService cacheService)
    {
        _subscription = subscription;
        _cacheService = cacheService;
    }

    public async Task<bool> Handle(ActivateSubscriptionCommand request, CancellationToken cancellationToken)
    {

        var subscription = await _subscription.GetForUpdateAsync(request.id, cancellationToken);

        if (subscription == null) return false;

        subscription.Activate();

        await _subscription.SaveChangesAsync(cancellationToken);

        // "Apaga a chave 'metrics' do Redis agora mesmo!"
        await _cacheService.RemoveAsync("metrics", cancellationToken);

        return true;
    }

}
