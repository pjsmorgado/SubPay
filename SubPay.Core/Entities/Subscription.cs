using SubPay.Core.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SubPay.Core.Entities
{
    public class Subscription
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "O nome do cliente é obrigatório.")]
        [StringLength(100, ErrorMessage = "O nome do cliente nao pode exceder os 100 carateres.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "O emial de contacto é obrigatório.")]
        [EmailAddress(ErrorMessage = "Introduza um email válido.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 50000.00, ErrorMessage = "O valor deve estar entre 0.01 e 50.000,00.")]
        [Column(TypeName = "decimal(18,8)")]// <-- Isto diz ao SQL Server: Usa 18 dígitos no total e 2 casas decimais
        public decimal Amount { get; set; }

        // Adicionamos isto: Padrão ISO 4217 (ex: "EUR", "USD")
        // Limitamos no SQL a 3 caracteres para performance e consistência
        [Required]
        [StringLength(3)]
        [Column(TypeName = "varchar(3)")]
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
