using Microsoft.EntityFrameworkCore;
using SubPay.Core.Entities;

namespace SubPay.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Isto diz ao EF Core para criar uma tabela chamada "Subscriptions" baseada na nossa entidade
    public DbSet<Subscription> Subscriptions { get; set; }

    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // O TRUQUE DE ARQUITETO: Assembly Scanning para configurações!
        // Ele varre a Infrastructure e regista automaticamente TODAS as classes
        // que implementem IEntityTypeConfiguration, agora e no futuro!
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
