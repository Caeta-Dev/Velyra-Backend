using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface IPlanoRepository
{
    Task<Plano?> GetByIdAsync(Guid id);
    Task<IEnumerable<Plano>> GetAllAsync();
    Task AddAsync(Plano plano);
    void Update(Plano plano);
    void Delete(Plano plano);
    Task SaveChangesAsync();
}
