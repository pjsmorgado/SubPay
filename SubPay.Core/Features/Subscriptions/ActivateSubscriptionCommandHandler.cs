using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions
{
    public record ActivateSubscriptionCommand(Guid id) : IRequest<bool>;
    public class ActivateSubscriptionCommandHandler : IRequestHandler<ActivateSubscriptionCommand, bool>
    {
        private readonly ISubscriptionRepository _subscription;

        public ActivateSubscriptionCommandHandler(ISubscriptionRepository subscription)
        {
            _subscription = subscription;
        }

        public async Task<bool> Handle(ActivateSubscriptionCommand request, CancellationToken cancellationToken)
        {
            var subscription = await _subscription.GetForUpdateAsync(request.id, cancellationToken);

            if (subscription == null) return false;

            bool WasActivatedWithSucess = subscription.Activate();

            if (!WasActivatedWithSucess) return false;

            await _subscription.SaveChangesAsync(cancellationToken);

            return true;
        }

    }
}
