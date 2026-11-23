using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;
public record CancelSubscriptionCommand(Guid Id) : IRequest<bool>;

public class CancelSubscriptionCommandHandler : IRequestHandler<CancelSubscriptionCommand, bool>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ICacheService _cacheService;

    public CancelSubscriptionCommandHandler(ISubscriptionRepository subscriptionRepository, ICacheService cacheService)
    {
        _subscriptionRepository = subscriptionRepository;
        _cacheService = cacheService;
    }

    public async Task<bool> Handle(CancelSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var subscription = await _subscriptionRepository.GetForUpdateAsync(request.Id, cancellationToken);

        if (subscription == null) return false;

        subscription.Cancel();

        await _subscriptionRepository.SaveChangesAsync(cancellationToken);

        // "Apaga a chave 'metrics' do Redis agora mesmo!"
        await _cacheService.RemoveAsync("metrics", cancellationToken);

        return true;
    }
}


