using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class AlunoRepository : IAlunoRepository
{
    private readonly AppDbContext _context;

    public AlunoRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Aluno?> GetByIdAsync(Guid id)
    {
        return await _context.Alunos.FindAsync(id);
    }

    public async Task<Aluno?> GetByIdWithPlanoAndPagamentosAsync(Guid id)
    {
        return await _context.Alunos
            .Include(a => a.Plano)
            .Include(a => a.Pagamentos)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IEnumerable<Aluno>> GetAllAsync()
    {
        return await _context.Alunos.ToListAsync();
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
