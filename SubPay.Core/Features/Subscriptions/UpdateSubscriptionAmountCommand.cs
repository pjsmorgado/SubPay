
using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record UpdateSubscriptionAmountCommand(Guid Id, decimal NewAmount) : IRequest<bool>;

public class UpdateSubscriptionAmountCommandHandler : IRequestHandler<UpdateSubscriptionAmountCommand, bool>
{
    private readonly ISubscriptionRepository _subscriptionRepository;

    public UpdateSubscriptionAmountCommandHandler(ISubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<bool> Handle(UpdateSubscriptionAmountCommand command, CancellationToken cancellation)
    {
        var subscription = await _subscriptionRepository.GetForUpdateAsync(command.Id, cancellation);

        if (subscription == null) return false;

        if (command.NewAmount <= 0) return false;

        subscription.Amount = command.NewAmount;

        await _subscriptionRepository.SaveChangesAsync(cancellation);

        return true;

    }
}


