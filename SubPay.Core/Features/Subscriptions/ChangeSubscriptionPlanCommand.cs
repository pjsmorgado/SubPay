using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record ChangeSubscriptionPlanCommand(Guid Id, Enums.SubscriptionPlanType NewSubscriptionPlanType, decimal NewAmount) : IRequest<bool>;

public class ChangeSubscriptionPlanCommandHandler : IRequestHandler<ChangeSubscriptionPlanCommand, bool>
{
    private readonly ISubscriptionRepository _subscriptionRepository;

    public ChangeSubscriptionPlanCommandHandler(ISubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<bool> Handle(ChangeSubscriptionPlanCommand command, CancellationToken cancellation)
    {
        if (command == null) return false;
        if (command.Id == Guid.Empty) return false;

        var subscription = await _subscriptionRepository.GetForUpdateAsync(command.Id, cancellation);

        if (subscription == null) return false;

        subscription.ChangePlan(command.NewSubscriptionPlanType, command.NewAmount);

        await _subscriptionRepository.SaveChangesAsync(cancellation);

        return true;
    }
}
