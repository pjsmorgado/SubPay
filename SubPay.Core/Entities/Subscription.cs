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

        [Required(ErrorMessage = "O nome do plano é obrigatório.")]
        [StringLength(50)]
        public string PlanName { get; set; } = string.Empty; // ex: "Mensal", "Anual"
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


        // [ADICIONAR ISTO]: A Lógica de Negócio Real (Domain Logic)
        public bool Cancel()
        {
            // Regra de Ouro: Se já estiver inativa, a operação falha
            if (!IsActive)
                return false;

            IsActive = false;
            return true;
        }

        public bool Activate()
        {
            // Regra de Ouro: Se já estiver inativa, a operação falha
            if (IsActive)
                return false;

            IsActive = true;
            return true;
        }
    }
}
