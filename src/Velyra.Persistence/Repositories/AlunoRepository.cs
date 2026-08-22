using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class AlunoRepository : IAlunoRepository
{
    private readonly AppDbContext _context;
    private readonly ITenantProvider _tenantProvider;

    public AlunoRepository(AppDbContext context, ITenantProvider tenantProvider)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _tenantProvider = tenantProvider ?? throw new ArgumentNullException(nameof(tenantProvider));
    }

    public async Task<Aluno?> GetByIdAsync(Guid id)
    {
        var tenantId = _tenantProvider.GetTenantId();
        return await _context.Alunos.FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId);
    }

    public async Task<Aluno?> GetByIdWithPlanoAndPagamentosAsync(Guid id)
    {
        var tenantId = _tenantProvider.GetTenantId();
        return await _context.Alunos
            .Include(a => a.Plano)
            .Include(a => a.Pagamentos)
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId);
    }

    public async Task<IEnumerable<Aluno>> GetAllAsync()
    {
        var tenantId = _tenantProvider.GetTenantId();
        return await _context.Alunos.Where(a => a.TenantId == tenantId).ToListAsync();
    }

    public async Task<(IEnumerable<Aluno> Items, int TotalCount)> GetPagedAsync(
        string? nome,
        string? email,
        string? cpf,
        bool? ativo,
        int pageNumber,
        int pageSize)
    {
        var tenantId = _tenantProvider.GetTenantId();
        var query = _context.Alunos.Where(a => a.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(nome))
        {
            query = query.Where(a => a.Nome.Contains(nome));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            query = query.Where(a => a.Email.Contains(email));
        }

        if (!string.IsNullOrWhiteSpace(cpf))
        {
            query = query.Where(a => a.CPF == cpf);
        }

        if (ativo.HasValue)
        {
            query = query.Where(a => a.Ativo == ativo.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(a => a.Nome)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<bool> ExistsByCpfAsync(string cpf)
    {
        var tenantId = _tenantProvider.GetTenantId();
        return await _context.Alunos.AnyAsync(a => a.CPF == cpf && a.TenantId == tenantId);
    }

    public async Task AddAsync(Aluno aluno)
    {
        await _context.Alunos.AddAsync(aluno);
    }

    public void Update(Aluno aluno)
    {
        _context.Alunos.Update(aluno);
    }

    public void Delete(Aluno aluno)
    {
        _context.Alunos.Remove(aluno);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
