using System;
using Microsoft.AspNetCore.Http;
using Velyra.Domain.Interfaces;

namespace Velyra.Api.Providers;

public class HttpTenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    public Guid GetTenantId()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            throw new UnauthorizedAccessException("Contexto HTTP indisponível para determinar o tenant.");
        }

        if (httpContext.User.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("Autenticação necessária.");
        }

        if (!Guid.TryParse(httpContext.User.FindFirst("tenant_id")?.Value, out var tenantId) || tenantId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Tenant não identificado na credencial.");
        }

        return tenantId;
    }
}
