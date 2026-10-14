using MediatR;

namespace SubPay.Core.Features.Subscriptions;

// Definimos o contrato: Este comando recebe os dados e promete retornar um Guid (o ID da nova subscrição)
public class CreateSubscriptionCommand : IRequest<Guid>
{
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EUR";
    public string PlanName { get; set; } = string.Empty;
}
