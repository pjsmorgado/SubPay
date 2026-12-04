using Microsoft.Extensions.Logging;
using SubPay.Billing.Grpc;
using SubPay.Core.Interfaces;

namespace SubPay.Infrastructure.Services;

public class GrpcBillingRiskService : IBillingRiskService
{
    private readonly BillingRisk.BillingRiskClient _client;
    private readonly ILogger<GrpcBillingRiskService> _logger;

    public GrpcBillingRiskService(
        BillingRisk.BillingRiskClient client,
        ILogger<GrpcBillingRiskService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<bool> HasOverdueInvoicesAsync(string email, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[gRPC CLIENT] A consultar risco financeiro binário para: {Email}", email);

        var request = new CustomerStatusRequest { Email = email };

        // A chamada HTTP/2 binária ao servidor gRPC!
        var response = await _client.CheckCustomerStatusAsync(request, cancellationToken: cancellationToken);

        _logger.LogInformation("[gRPC CLIENT] Resposta do servidor gRPC: Bloqueado={Blocked} | Msg={Message}",
            response.HasOverdueInvoices, response.Message);

        return response.HasOverdueInvoices;
    }
}