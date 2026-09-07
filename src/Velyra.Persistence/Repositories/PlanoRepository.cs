using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class PlanoRepository : IPlanoRepository
{
    private readonly AppDbContext _context;
    private readonly ITenantProvider _tenantProvider;

    public PlanoRepository(
        AppDbContext context,
        ITenantProvider tenantProvider)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _tenantProvider = tenantProvider ?? throw new ArgumentNullException(nameof(tenantProvider));
    }

    public async Task<Plano?> GetByIdAsync(Guid id)
    {
        var tenantId = _tenantProvider.GetTenantId();

        return await _context.Planos
            .FirstOrDefaultAsync(p =>
                p.Id == id &&
                p.TenantId == tenantId);
    }

    public async Task<IEnumerable<Plano>> GetAllAsync()
    {
        var tenantId = _tenantProvider.GetTenantId();

        return await _context.Planos
            .Where(p => p.TenantId == tenantId)
            .ToListAsync();
    }

    public async Task AddAsync(Plano plano)
    {
        await _context.Planos.AddAsync(plano);
    }

    public void Update(Plano plano)
    {
        _context.Planos.Update(plano);
    }

    public void Delete(Plano plano)
    {
        _context.Planos.Remove(plano);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}