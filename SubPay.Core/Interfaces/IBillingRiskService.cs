namespace SubPay.Core.Interfaces;

public interface IBillingRiskService
{
    Task<bool> HasOverdueInvoicesAsync(string email, CancellationToken cancellationToken = default);
}