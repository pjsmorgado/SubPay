using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces; // <-- Usamos a nova interface

namespace SubPay.Core.Features.Subscriptions;

public class GetAllSubscriptionsQuery : IRequest<IEnumerable<Subscription>> { }

public class GetAllSubscriptionsQueryHandler : IRequestHandler<GetAllSubscriptionsQuery, IEnumerable<Subscription>>
{
    private readonly ISubscriptionRepository _repository;
    public GetAllSubscriptionsQueryHandler(ISubscriptionRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<Subscription>> Handle(GetAllSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetAllAsync(cancellationToken);
    }
}


