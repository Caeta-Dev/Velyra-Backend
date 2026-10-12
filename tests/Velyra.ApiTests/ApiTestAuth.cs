using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Velyra.Api.Security;
using Velyra.Application.Interfaces;
using Velyra.Domain.Entities;

namespace Velyra.ApiTests;

internal static class ApiTestAuth
{
    private const string SigningKey = "Velyra-API-tests-only-signing-key-2026-10-12";

    public static void ConfigureJwt(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:SigningKey"] = SigningKey,
                ["TenantRouting:BaseDomain"] = "localhost"
            }));
    }

    public static void UseGuidHostResolver(IServiceCollection services)
    {
        services.RemoveAll<ILoginTenantResolver>();
        services.AddScoped<ILoginTenantResolver, GuidHostTenantResolver>();
    }

    public static HttpRequestMessage Request(HttpMethod method, string path, Guid tenantId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Host = $"{tenantId:N}.localhost";
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(tenantId));
        return request;
    }

    public static string Token(Guid tenantId)
    {
        var settings = new JwtSettings(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "Velyra",
                ["Jwt:Audience"] = "Velyra.Api",
                ["Jwt:SigningKey"] = SigningKey,
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenDays"] = "7"
            }).Build());

        return new JwtTokenService(settings).GenerateAccessToken(new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId
        }).Token;
    }

    public static string ExpiredToken(Guid tenantId)
    {
        var token = new JwtSecurityToken(
            issuer: "Velyra",
            audience: "Velyra.Api",
            claims: [new Claim("tenant_id", tenantId.ToString())],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class GuidHostTenantResolver : ILoginTenantResolver
    {
        private readonly IHttpContextAccessor _contextAccessor;

        public GuidHostTenantResolver(IHttpContextAccessor contextAccessor) => _contextAccessor = contextAccessor;

        public Task<Guid?> ResolveTenantIdAsync()
        {
            var host = _contextAccessor.HttpContext?.Request.Host.Host;
            var slug = host?.Split('.')[0];
            return Task.FromResult(Guid.TryParseExact(slug, "N", out var tenantId)
                ? (Guid?)tenantId
                : null);
        }
    }
}
