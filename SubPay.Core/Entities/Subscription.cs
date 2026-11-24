using SubPay.Core.Enums;


namespace SubPay.Core.Entities
{
    public class Subscription
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string CustomerName { get; set; } = string.Empty;



        public string Email { get; set; } = string.Empty;


        public decimal Amount { get; set; }

        // Adicionamos isto: Padrão ISO 4217 (ex: "EUR", "USD")
        // Limitamos no SQL a 3 caracteres para performance e consistência

        public string Currency { get; set; } = "EUR"; //Default

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public SubscriptionPlanType PlanType { get; private set; }
        public SubscriptionStatus Status { get; private set; } = SubscriptionStatus.Pendente;
        public DateTime StartDate { get; private set; } = DateTime.UtcNow;
        public DateTime EndDate { get; private set; }

        protected Subscription() { }

        public Subscription(string customerName, string email, decimal amount, string currency, SubscriptionPlanType planType)
        {
            CustomerName = customerName;
            Email = email;
            Amount = amount;
            Currency = currency;
            PlanType = planType;
            // Definir a data de término com base no tipo de plano
            EndDate = CalculateEndDate(StartDate, PlanType);
        }



        // [ADICIONAR ISTO]: A Lógica de Negócio Real (Domain Logic)
        public void Cancel()
        {
            if (Status is SubscriptionStatus.Cancelada)
                throw new InvalidOperationException("A subscrição já se encontra cancelada.");

            if (Status is SubscriptionStatus.Expirada)
                throw new InvalidOperationException("Uma subscrição expirada não pode ser cancelada.");

            Status = SubscriptionStatus.Cancelada;

        }

        public void Activate()
        {
            if (Status is SubscriptionStatus.Ativa)
                throw new InvalidOperationException("A subscrição já se encontra ativa.");

            if (Status is SubscriptionStatus.Cancelada)
                throw new InvalidOperationException("Subscrições canceladas não podem ser reativadas. Crie uma nova subscrição.");

            if (Status is SubscriptionStatus.Expirada)
            {
                StartDate = DateTime.UtcNow;
                EndDate = CalculateEndDate(StartDate, PlanType);
            }

            Status = SubscriptionStatus.Ativa;

        }

        public void Expire()
        {
            if (Status is SubscriptionStatus.Expirada)
                throw new InvalidOperationException("A subscrição já se encontra expirada.");

            if (Status is SubscriptionStatus.Cancelada)
                throw new InvalidOperationException("Uma subscrição cancelada não pode expirar.");

            if (Status is not SubscriptionStatus.Ativa)
                throw new InvalidOperationException("Apenas subscrições ativas podem expirar.");

            if (DateTime.UtcNow < EndDate)
                throw new InvalidOperationException("A subscrição ainda se encontra dentro do periodo de validade.");

            Status = SubscriptionStatus.Expirada;
        }

        private static DateTime CalculateEndDate(DateTime startDate, SubscriptionPlanType planType)
        {
            return planType switch
            {
                SubscriptionPlanType.Mensal => startDate.AddMonths(1),
                SubscriptionPlanType.Fidelizado => startDate.AddMonths(6), // Exemplo: Fidelizado dura 6 meses
                SubscriptionPlanType.Anual => startDate.AddYears(1),
                _ => throw new ArgumentOutOfRangeException(nameof(planType), "Tipo de plano desconhecido")
            };
        }

        public void ChangePlan(Enums.SubscriptionPlanType planType, decimal newAmount)
        {
            if (Status is not Enums.SubscriptionStatus.Ativa)
                throw new InvalidOperationException("A subscrição não se encontra ativa.");

            if (PlanType == planType)
                throw new InvalidOperationException("Plano já se encontra subscrito.");

            if (newAmount <= 0)
                throw new InvalidOperationException("Valor indicado inválido.");

            if (Amount != newAmount)
                Amount = newAmount;

            PlanType = planType;
            StartDate = DateTime.UtcNow;
            EndDate = CalculateEndDate(StartDate, PlanType);

        }

        public void ApplyDiscount(decimal discountAmount)
        {
            if (Status is not SubscriptionStatus.Ativa) throw new InvalidOperationException("Apenas subscrições ativas podem receber descontos.");

            if (discountAmount <= 0) throw new ArgumentOutOfRangeException(nameof(discountAmount), "O valor do desconto deve ser superior a zero.");

            if (Amount <= discountAmount) throw new InvalidOperationException("O desconto não pode ser igual ou superior ao valor da subscrição.");

            Amount -= discountAmount;
        }
    }
}
