using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;
public record CancelSubscriptionCommand(Guid Id) : IRequest<bool>;

public class CancelSubscriptionCommandHandler : IRequestHandler<CancelSubscriptionCommand, bool>
{
    private readonly ISubscriptionRepository _subscriptionRepository;

    public CancelSubscriptionCommandHandler(ISubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<bool> Handle(CancelSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var subscription = await _subscriptionRepository.GetForUpdateAsync(request.Id, cancellationToken);

        if (subscription == null) return false;

        //if (!subscription.IsActive) return false;

        //subscription.IsActive = false;

        bool WasCanceledWithSucess = subscription.Cancel();

        if (!WasCanceledWithSucess) return false;

        await _subscriptionRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}


