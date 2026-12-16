using Velyra.Application.Interfaces;

namespace Velyra.Api.Middleware;

public sealed class TenantHostValidationMiddleware
{
    private readonly RequestDelegate _next;

    public TenantHostValidationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ILoginTenantResolver tenantResolver)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var claim = context.User.FindFirst("tenant_id")?.Value;
            var hostTenantId = await tenantResolver.ResolveTenantIdAsync();

            if (!Guid.TryParse(claim, out var tokenTenantId) || tokenTenantId == Guid.Empty ||
                hostTenantId != tokenTenantId)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await _next(context);
    }
}
