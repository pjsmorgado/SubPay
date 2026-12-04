using Grpc.Core;

namespace SubPay.Billing.Grpc.Services;

public class BillingRiskService : BillingRisk.BillingRiskBase
{
    private readonly ILogger<BillingRiskService> _logger;

    public BillingRiskService(ILogger<BillingRiskService> logger)
    {
        _logger = logger;
    }

    public override Task<CustomerStatusResponse> CheckCustomerStatus(
        CustomerStatusRequest request,
        ServerCallContext context)
    {
        _logger.LogInformation("[gRPC SERVER] A verificar situação financeira ultrarrápida para: {Email}", request.Email);

        // Simulação de regra de negócio: se o email contiver "blocked", recusamos por dívida!
        if (request.Email.Contains("blocked", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new CustomerStatusResponse
            {
                HasOverdueInvoices = true,
                PendingAmount = 250.50,
                Message = "Cliente bloqueado devido a faturas vencidas."
            });
        }

        return Task.FromResult(new CustomerStatusResponse
        {
            HasOverdueInvoices = false,
            PendingAmount = 0,
            Message = "Cliente sem pendências financeiras."
        });
    }
}