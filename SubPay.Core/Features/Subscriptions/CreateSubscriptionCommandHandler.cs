using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces; // <-- Usamos a nova interface

namespace SubPay.Core.Features.Subscriptions;

public record CreateSubscriptionCommand(
    string CustomerName,
    string Email,
    decimal Amount,
    string Currency,
    Enums.SubscriptionPlanType Plantype
) : IRequest<Guid>;
public class CreateSubscriptionCommandHandler : IRequestHandler<CreateSubscriptionCommand, Guid>
{
    private readonly ISubscriptionRepository _repository;
    private readonly ICacheService _cacheService; // <-- Injetamos a interface de cache

    // Injetamos a abstração (interface) e não a implementação física (Dbcontext)
    public CreateSubscriptionCommandHandler(ISubscriptionRepository repository, ICacheService cacheService)
    {
        _repository = repository;
        _cacheService = cacheService;
    }

    public async Task<Guid> Handle(CreateSubscriptionCommand request, CancellationToken cancellationToken)
    {

        var subscription = new Subscription(
            request.CustomerName,
            request.Email,
            request.Amount,
            request.Currency,
            request.Plantype
        );

        // Chamamos o repositório. O Handler não faz ideia que isto vai para o SQL Server!
        var subscriptionId = await _repository.AddAsync(subscription, cancellationToken);

        // "Apaga a chave 'metrics' do Redis agora mesmo!"
        await _cacheService.RemoveAsync("metrics", cancellationToken);

        return subscriptionId;
    }
}
