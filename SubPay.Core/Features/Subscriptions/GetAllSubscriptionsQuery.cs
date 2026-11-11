using MediatR;
using SubPay.Core.Common;
using SubPay.Core.Enums;
using SubPay.Core.Interfaces; // <-- Usamos a nova interface

namespace SubPay.Core.Features.Subscriptions;


public record SubscriptionSummaryDto(Guid Id,
    string CustomerName,
    SubscriptionPlanType PlanType,
    SubscriptionStatus Status,
    decimal Amount,
    string Currency,
    DateTime EndDate);

public record GetAllSubscriptionsQuery(int PageNumber = 1, int PageSize = 10) : IRequest<PagedResult<SubscriptionSummaryDto>>;

public class GetAllSubscriptionsQueryHandler : IRequestHandler<GetAllSubscriptionsQuery, PagedResult<SubscriptionSummaryDto>>
{
    private readonly ISubscriptionReadRepository _repository;
    public GetAllSubscriptionsQueryHandler(ISubscriptionReadRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<SubscriptionSummaryDto>> Handle(GetAllSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        return await _repository.GetAllAsync(request.PageNumber, request.PageSize, cancellationToken);
    }
}


