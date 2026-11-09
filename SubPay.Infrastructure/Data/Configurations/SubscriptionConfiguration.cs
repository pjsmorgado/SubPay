using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubPay.Core.Entities;

namespace SubPay.Infrastructure.Data.Configurations;

public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        // 1. Tabela e Chave Primária
        builder.ToTable("Subscriptions");
        builder.HasKey(s => s.Id);

        // 2. Textos e Restrições de Tamanho
        builder.Property(s => s.CustomerName)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(s => s.Email)
               .IsRequired()
               .HasMaxLength(150);

        // 3. Tipos Numéricos e Criptográficos
        builder.Property(s => s.Amount)
               .IsRequired()
               .HasColumnType("decimal(18,8)");

        builder.Property(s => s.Currency)
               .IsRequired()
               .HasMaxLength(3)
               .HasColumnType("varchar(3)");

        // 4. Enums e Datas
        builder.Property(s => s.PlanType)
               .IsRequired();

        builder.Property(s => s.Status)
               .IsRequired();

        builder.Property(s => s.StartDate)
               .IsRequired();

        builder.Property(s => s.EndDate)
               .IsRequired();

        builder.Property(s => s.CreatedAt)
               .IsRequired();


    }
}
