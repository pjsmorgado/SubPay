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
    private readonly IBillingRiskService _billingRiskService; // <-- Injetamos a interface de risco financeiro

    // Injetamos a abstração (interface) e não a implementação física (Dbcontext)
    public CreateSubscriptionCommandHandler(ISubscriptionRepository repository, ICacheService cacheService, IBillingRiskService billingRiskService)
    {
        _repository = repository;
        _cacheService = cacheService;
        _billingRiskService = billingRiskService;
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

        var hasOverdueInvoices = await _billingRiskService.HasOverdueInvoicesAsync(request.Email, cancellationToken);

        if (hasOverdueInvoices)
        {
            throw new InvalidOperationException("Não é possível criar a subscrição: o cliente possui faturas em atraso.");
        }

        // Chamamos o repositório. O Handler não faz ideia que isto vai para o SQL Server!
        var subscriptionId = await _repository.AddAsync(subscription, cancellationToken);

        // "Apaga a chave 'metrics' do Redis agora mesmo!"
        await _cacheService.RemoveAsync("metrics", cancellationToken);

        return subscriptionId;
    }
}
