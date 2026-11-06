using Microsoft.EntityFrameworkCore;
using SubPay.Core.Common;
using SubPay.Core.Entities;
using SubPay.Core.Features.Subscriptions;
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

    public async Task<PagedResult<SubscriptionSummaryDto>> GetAllAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await _context.Subscriptions.AsNoTracking().CountAsync(cancellationToken);
        var items = await _context.Subscriptions.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SubscriptionSummaryDto(
                s.Id,
                s.CustomerName,
                s.PlanType,
                s.Status,
                s.Amount,
                s.Currency,
                s.EndDate
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<SubscriptionSummaryDto>(items, pageNumber, pageSize, totalCount);

    }
}
