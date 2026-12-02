using SubPay.Core.Enums;

namespace SubPay.Core.Events;

public record SubscriptionActivatedIntegrationEvent(
    Guid EventId,
    Guid SubscriptionId,
    string CustomerName,
    string CustomerEmail,
    decimal Amount,
    string Currency,
    SubscriptionPlanType PlanType,
    DateTime ActivatedAt
);