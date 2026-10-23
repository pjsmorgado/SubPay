using Microsoft.EntityFrameworkCore;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;
using SubPay.Infrastructure.Data;

namespace SubPay.Infrastructure.Repositories;

// A classe da infraestrutura implementa (assina) a interface do Core
public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly AppDbContext _context;

    public SubscriptionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> AddAsync(Subscription subscription, CancellationToken cancellationToken)
    {
        _context.Subscriptions.Add(subscription);
        await _context.SaveChangesAsync(cancellationToken);

        return subscription.Id;
    }

    public async Task<IEnumerable<Subscription>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.Subscriptions.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {

        return await _context.Subscriptions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Subscription?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Subscriptions.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken)
    {
        _context.Remove(subscription);
        await _context.SaveChangesAsync(cancellationToken);
    }


}
