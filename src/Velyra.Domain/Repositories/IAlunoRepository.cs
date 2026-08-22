using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface IAlunoRepository
{
    Task<Aluno?> GetByIdAsync(Guid id);
    Task<Aluno?> GetByIdWithPlanoAndPagamentosAsync(Guid id);
    Task<IEnumerable<Aluno>> GetAllAsync();
    Task AddAsync(Aluno aluno);
    void Update(Aluno aluno);
    void Delete(Aluno aluno);
    Task SaveChangesAsync();
}
