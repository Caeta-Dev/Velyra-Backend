using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> GetByEmailAsync(Guid tenantId, string email);
    Task<Usuario?> GetByIdAsync(Guid tenantId, Guid id);
    Task<Usuario?> GetByRefreshTokenHashAsync(Guid tenantId, string tokenHash);
    Task AddAsync(Usuario usuario);
    void Update(Usuario usuario);
    Task SaveChangesAsync();
}
