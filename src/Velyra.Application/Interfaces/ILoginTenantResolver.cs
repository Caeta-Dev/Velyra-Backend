namespace Velyra.Application.Interfaces;

public interface ILoginTenantResolver
{
    Task<Guid?> ResolveTenantIdAsync();
}
