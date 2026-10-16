using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class TenantRepository : ITenantRepository
{
    private readonly AppDbContext _context;

    public TenantRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public Task<Tenant?> GetBySlugAsync(string slug)
    {
        return _context.Tenants.FirstOrDefaultAsync(t => t.Slug == slug);
    }
}
