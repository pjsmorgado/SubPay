using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

//public class GetSubscriptionByIdQuery : IRequest<Subscription?>
//{
//    public Guid Id { get; init; } // init impede que o ID seja alterado após a criação

//    public GetSubscriptionByIdQuery(Guid id) => Id = id;

//}
public record GetSubscriptionByIdQuery(Guid Id) : IRequest<Subscription?>;

public class GetSubscriptionByIdQueryHandler : IRequestHandler<GetSubscriptionByIdQuery, Subscription?>
{
    private readonly ISubscriptionRepository _repository;

    public GetSubscriptionByIdQueryHandler(ISubscriptionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Subscription?> Handle(GetSubscriptionByIdQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(request.Id, cancellationToken);
    }
}

