using Microsoft.EntityFrameworkCore;
using SubPay.Core.Entities;
using SubPay.Core.Interfaces;
using SubPay.Infrastructure.Data;

namespace SubPay.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;
    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(User user, CancellationToken cancellation)
    {
        await _context.Users.AddAsync(user, cancellation);
        await SaveContextAsync(cancellation);
    }

    public async Task<bool> ExistByEmailAsync(string email, CancellationToken cancellation)
    {
        return await _context.Users.AsNoTracking().AnyAsync(e => e.Email == email, cancellation);
    }

    public async Task SaveContextAsync(CancellationToken cancellation)
    {
        await _context.SaveChangesAsync(cancellation);
    }
}
