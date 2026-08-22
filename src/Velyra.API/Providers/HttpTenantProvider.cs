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

        if (!httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantIdValues) ||
            string.IsNullOrWhiteSpace(tenantIdValues.ToString()))
        {
            throw new UnauthorizedAccessException("O cabeçalho 'X-Tenant-Id' é obrigatório.");
        }

        var tenantIdStr = tenantIdValues.ToString();

        if (!Guid.TryParse(tenantIdStr, out var tenantId) || tenantId == Guid.Empty)
        {
            throw new ArgumentException("O cabeçalho 'X-Tenant-Id' informado é inválido.");
        }

        return tenantId;
    }
}
