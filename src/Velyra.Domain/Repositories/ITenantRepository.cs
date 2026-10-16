using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface ITenantRepository
{
    Task<Tenant?> GetBySlugAsync(string slug);
}
