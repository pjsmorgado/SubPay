using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

//public class GetSubscriptionByIdQuery : IRequest<Subscription?>
//{
//    public Guid Id { get; init; } // init impede que o ID seja alterado após a criação

//    public GetSubscriptionByIdQuery(Guid id) => Id = id;

//}
public record GetSubscriptionByIdQuery(Guid Id) : IRequest<SubscriptionSummaryDto?>;

public class GetSubscriptionByIdQueryHandler : IRequestHandler<GetSubscriptionByIdQuery, SubscriptionSummaryDto?>
{
    private readonly ISubscriptionReadRepository _repository;

    public GetSubscriptionByIdQueryHandler(ISubscriptionReadRepository repository)
    {
        _repository = repository;
    }

    public async Task<SubscriptionSummaryDto?> Handle(GetSubscriptionByIdQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(request.Id, cancellationToken);
    }
}

