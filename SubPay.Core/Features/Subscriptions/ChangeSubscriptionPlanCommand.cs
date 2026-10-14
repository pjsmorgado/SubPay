using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record ChangeSubscriptionPlanCommand(Guid Id, String NewSubscriptionPlanName, decimal NewAmount) : IRequest<bool>;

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
        if (string.IsNullOrWhiteSpace(command.NewSubscriptionPlanName)) return false;
        if (command.NewAmount <= 0) return false;

        var subscription = await _subscriptionRepository.GetForUpdateAsync(command.Id, cancellation);

        if (subscription == null) return false;
        if (!subscription.IsActive) return false;
        if (subscription.PlanName == command.NewSubscriptionPlanName) return false;

        subscription.PlanName = command.NewSubscriptionPlanName;
        subscription.Amount = command.NewAmount;

        await _subscriptionRepository.SaveChangesAsync(cancellation);

        return true;
    }
}
