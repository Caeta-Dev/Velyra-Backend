using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _context;

    public UsuarioRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Usuario?> GetByEmailAsync(Guid tenantId, string email)
    {
        return await _context.Usuarios
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Email == email);
    }

    public async Task<Usuario?> GetByIdAsync(Guid tenantId, Guid id)
    {
        return await _context.Usuarios
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == id);
    }

    public async Task<Usuario?> GetByRefreshTokenHashAsync(Guid tenantId, string tokenHash)
    {
        return await _context.Usuarios
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.TenantId == tenantId &&
                u.RefreshTokens.Any(r => r.TokenHash == tokenHash));
    }

    public async Task AddAsync(Usuario usuario)
    {
        await _context.Usuarios.AddAsync(usuario);
    }

    public void Update(Usuario usuario)
    {
        _context.Usuarios.Update(usuario);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
