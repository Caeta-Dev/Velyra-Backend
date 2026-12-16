using Velyra.Application.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.Api.Providers;

public class SubdomainLoginTenantResolver : ILoginTenantResolver
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITenantRepository _tenantRepository;
    private readonly IConfiguration _configuration;

    public SubdomainLoginTenantResolver(
        IHttpContextAccessor httpContextAccessor,
        ITenantRepository tenantRepository,
        IConfiguration configuration)
    {
        _httpContextAccessor = httpContextAccessor;
        _tenantRepository = tenantRepository;
        _configuration = configuration;
    }

    public async Task<Guid?> ResolveTenantIdAsync()
    {
        var host = _httpContextAccessor.HttpContext?.Request.Host.Host.TrimEnd('.');
        var baseDomain = _configuration["TenantRouting:BaseDomain"]?.Trim().TrimEnd('.');

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(baseDomain))
            return null;

        var suffix = "." + baseDomain;
        if (!host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            return null;

        var slug = host[..^suffix.Length];
        if (!IsValidSlug(slug))
            return null;

        var tenant = await _tenantRepository.GetBySlugAsync(slug.ToLowerInvariant());
        return tenant?.Id;
    }

    private static bool IsValidSlug(string slug)
    {
        if (slug.Length is < 1 or > 63 || slug[0] == '-' || slug[^1] == '-')
            return false;

        return slug.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-');
    }
}
