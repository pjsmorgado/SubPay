using MediatR;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces; // <-- Usamos a nova interface

namespace SubPay.Core.Features.Subscriptions;

public class CreateSubscriptionCommandHandler : IRequestHandler<CreateSubscriptionCommand, Guid>
{
    private readonly ISubscriptionRepository _repository;

    // Injetamos a abstração (interface) e não a implementação física (Dbcontext)
    public CreateSubscriptionCommandHandler(ISubscriptionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> Handle(CreateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var subscription = new Subscription
        {
            CustomerName = request.CustomerName,
            Email = request.Email,
            Amount = request.Amount,
            Currency = request.Currency,
            PlanName = request.PlanName
        };

        // Chamamos o repositório. O Handler não faz ideia que isto vai para o SQL Server!
        return await _repository.AddAsync(subscription, cancellationToken);
    }
}
