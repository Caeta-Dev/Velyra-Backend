using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class PlanoRepository : IPlanoRepository
{
    private readonly AppDbContext _context;

    public PlanoRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Plano?> GetByIdAsync(Guid id)
    {
        return await _context.Planos.FindAsync(id);
    }

    public async Task<IEnumerable<Plano>> GetAllAsync()
    {
        return await _context.Planos.ToListAsync();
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
