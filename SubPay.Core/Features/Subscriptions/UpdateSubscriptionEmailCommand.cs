using MediatR;
using SubPay.Core.Interfaces;

namespace SubPay.Core.Features.Subscriptions;

public record UpdateSubscriptionEmailCommand(Guid Id, string NewEmail) : IRequest<bool>;

public class UpdateSubscriptionEmailHandler : IRequestHandler<UpdateSubscriptionEmailCommand, bool>
{
    private readonly ISubscriptionRepository _repository;

    public UpdateSubscriptionEmailHandler(ISubscriptionRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> Handle(UpdateSubscriptionEmailCommand command, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(command.NewEmail)) return false;

        var subscription = await _repository.GetForUpdateAsync(command.Id, cancellation);

        if (subscription == null) return false;


        subscription.Email = command.NewEmail;

        await _repository.SaveChangesAsync(cancellation);

        return true;
    }
}

