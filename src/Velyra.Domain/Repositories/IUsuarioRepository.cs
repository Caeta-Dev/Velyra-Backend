using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> GetByEmailAsync(string email);
    Task<Usuario?> GetByIdAsync(Guid id);
    Task AddAsync(Usuario usuario);
    void Update(Usuario usuario);
    Task SaveChangesAsync();
}