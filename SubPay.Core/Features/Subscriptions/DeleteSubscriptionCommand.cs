
using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions
{
    public record DeleteSubscriptionCommand(Guid Id) : IRequest<bool>;

    public class DeleteSubscriptionCommandHandler : IRequestHandler<DeleteSubscriptionCommand, bool>
    {
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ICacheService _cacheService;

        public DeleteSubscriptionCommandHandler(ISubscriptionRepository subscriptionRepository, ICacheService cacheService)
        {
            _subscriptionRepository = subscriptionRepository;
            _cacheService = cacheService;
        }

        public async Task<bool> Handle(DeleteSubscriptionCommand command, CancellationToken cancellation)
        {
            if (command.Id == Guid.Empty) return false;

            var susbscription = await _subscriptionRepository.GetForUpdateAsync(command.Id, cancellation);

            if (susbscription == null) return false;

            await _subscriptionRepository.DeleteAsync(susbscription, cancellation);

            // "Apaga a chave 'metrics' do Redis agora mesmo!"
            await _cacheService.RemoveAsync("metrics", cancellation);

            return true;
        }
    }

}
