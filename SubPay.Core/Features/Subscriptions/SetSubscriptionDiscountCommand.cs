using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record SetSubscriptionDiscountCommand(Guid Id, decimal DiscountAmount) : IRequest<bool>;

public class SetSubscriptionDiscountCommandHandler : IRequestHandler<SetSubscriptionDiscountCommand, bool>
{
    private readonly ISubscriptionRepository _subscriptionRepository;

    public SetSubscriptionDiscountCommandHandler(ISubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<bool> Handle(SetSubscriptionDiscountCommand command, CancellationToken cancellationToken)
    {
        if (command.Id == Guid.Empty || command.DiscountAmount <= 0) return false;

        var subscription = await _subscriptionRepository.GetForUpdateAsync(command.Id, cancellationToken);

        if (subscription == null) return false;

        if (!subscription.IsActive) return false;

        if (subscription.Amount <= command.DiscountAmount) return false;

        subscription.Amount -= command.DiscountAmount;

        await _subscriptionRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}

