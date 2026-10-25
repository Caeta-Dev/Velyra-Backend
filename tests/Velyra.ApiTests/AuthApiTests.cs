using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Velyra.Application.DTOs.Auth;
using Velyra.Domain.Entities;
using Velyra.Infrastructure.Security;
using Velyra.Persistence;
using Xunit;

namespace Velyra.ApiTests;

public sealed class AuthApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private HttpClient _client = null!;

    public AuthApiTests(WebApplicationFactory<Program> factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
        _client = _factory.WithWebHostBuilder(builder =>
        {
            ApiTestAuth.ConfigureJwt(builder);
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor is not null)
                    services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(_dbContainer.GetConnectionString()));
            });
        }).CreateClient();

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _dbContainer.DisposeAsync();

    [Fact]
    public async Task Login_UsesHostTenant_AndProtectedEndpointsRejectCrossTenantAccess()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        await using (var db = CreateDbContext())
        {
            var hasher = new PasswordHasher();
            db.Tenants.AddRange(
                new Tenant { Id = tenantA, Nome = "Academia A", Slug = "academia-a" },
                new Tenant { Id = tenantB, Nome = "Academia B", Slug = "academia-b" });
            db.Usuarios.AddRange(
                new Usuario { Id = userA, TenantId = tenantA, Nome = "Usuario A", Email = "mesmo@email.test", SenhaHash = hasher.Hash("senha-a") },
                new Usuario { Id = Guid.NewGuid(), TenantId = tenantB, Nome = "Usuario B", Email = "mesmo@email.test", SenhaHash = hasher.Hash("senha-b") });
            await db.SaveChangesAsync();
        }

        using var login = LoginRequest("academia-a.localhost", "mesmo@email.test", "senha-a");
        var loginResponse = await _client.SendAsync(login);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        tokens.Should().NotBeNull();
        tokens!.AccessToken.Should().NotBeNullOrWhiteSpace();
        tokens.RefreshToken.Should().NotBeNullOrWhiteSpace();
        tokens.ExpiresAt.Should().BeAfter(DateTime.UtcNow);

        await using (var db = CreateDbContext())
        {
            var saved = await db.RefreshTokens.SingleAsync(r => r.UsuarioId == userA);
            saved.TokenHash.Should().NotBe(tokens.RefreshToken);
            saved.TokenHash.Should().Be(new Velyra.Api.Security.JwtTokenService(
                new Velyra.Api.Security.JwtSettings(TestConfiguration())).HashRefreshToken(tokens.RefreshToken));
        }

        using var create = AuthorizedRequest(HttpMethod.Post, "/api/planos", "academia-a.localhost", tokens.AccessToken);
        create.Headers.Add("X-Tenant-Id", tenantB.ToString());
        create.Content = JsonContent.Create(new Velyra.Application.DTOs.CreatePlanoDto
        {
            Nome = "Plano A", Valor = 100m, DuracaoMeses = 1
        });
        var created = await _client.SendAsync(create);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        await using (var db = CreateDbContext())
        {
            (await db.Planos.SingleAsync()).TenantId.Should().Be(tenantA);
        }

        using var crossTenant = AuthorizedRequest(HttpMethod.Get, "/api/planos", "academia-b.localhost", tokens.AccessToken);
        (await _client.SendAsync(crossTenant)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var wrongPassword = LoginRequest("academia-a.localhost", "mesmo@email.test", "senha-b");
        (await _client.SendAsync(wrongPassword)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var unknownHost = LoginRequest("desconhecida.localhost", "mesmo@email.test", "senha-a");
        (await _client.SendAsync(unknownHost)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ExpiredToken_IsRejectedByProtectedEndpoint()
    {
        using var request = AuthorizedRequest(HttpMethod.Get, "/api/planos", "academia-a.localhost", ApiTestAuth.ExpiredToken(Guid.NewGuid()));
        (await _client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_RotatesToken_RejectsReuse_AndRespectsHostTenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        await using (var db = CreateDbContext())
        {
            var hasher = new PasswordHasher();
            db.Tenants.AddRange(
                new Tenant { Id = tenantA, Nome = "Academia A", Slug = "refresh-a" },
                new Tenant { Id = tenantB, Nome = "Academia B", Slug = "refresh-b" });
            db.Usuarios.Add(new Usuario
            {
                Id = usuarioId,
                TenantId = tenantA,
                Nome = "Usuario Refresh",
                Email = "refresh@email.test",
                SenhaHash = hasher.Hash("senha-refresh")
            });
            await db.SaveChangesAsync();
        }

        using var login = LoginRequest("refresh-a.localhost", "refresh@email.test", "senha-refresh");
        var loginResponse = await _client.SendAsync(login);
        var original = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        original.Should().NotBeNull();

        using var crossTenant = RefreshRequest("refresh-b.localhost", original!.RefreshToken);
        (await _client.SendAsync(crossTenant)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var refresh = RefreshRequest("refresh-a.localhost", original.RefreshToken);
        var refreshResponse = await _client.SendAsync(refresh);
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>();
        rotated.Should().NotBeNull();
        rotated!.AccessToken.Should().NotBe(original.AccessToken);
        rotated.RefreshToken.Should().NotBe(original.RefreshToken);

        var tokenService = new Velyra.Api.Security.JwtTokenService(
            new Velyra.Api.Security.JwtSettings(TestConfiguration()));
        var originalHash = tokenService.HashRefreshToken(original.RefreshToken);
        var rotatedHash = tokenService.HashRefreshToken(rotated.RefreshToken);
        await using (var db = CreateDbContext())
        {
            var tokens = await db.RefreshTokens
                .Where(r => r.UsuarioId == usuarioId)
                .ToListAsync();
            tokens.Should().HaveCount(2);
            var revoked = tokens.Single(r => r.TokenHash == originalHash);
            revoked.RevogadoEm.Should().NotBeNull();
            revoked.SubstituidoPorTokenHash.Should().Be(rotatedHash);
            tokens.Single(r => r.TokenHash == rotatedHash).EstaAtivo.Should().BeTrue();
            tokens.Should().NotContain(r =>
                r.TokenHash == original.RefreshToken || r.TokenHash == rotated.RefreshToken);
        }

        using var reuse = RefreshRequest("refresh-a.localhost", original.RefreshToken);
        (await _client.SendAsync(reuse)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var authorized = AuthorizedRequest(
            HttpMethod.Get,
            "/api/planos",
            "refresh-a.localhost",
            rotated.AccessToken);
        (await _client.SendAsync(authorized)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ExpiredRefreshToken_IsRejected()
    {
        const string expiredToken = "expired-refresh-token";
        var tenantId = Guid.NewGuid();
        var tokenService = new Velyra.Api.Security.JwtTokenService(
            new Velyra.Api.Security.JwtSettings(TestConfiguration()));
        await using (var db = CreateDbContext())
        {
            db.Tenants.Add(new Tenant { Id = tenantId, Nome = "Academia Expirada", Slug = "refresh-expirada" });
            db.Usuarios.Add(new Usuario
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Nome = "Usuario Expirado",
                Email = "expirado@email.test",
                SenhaHash = new PasswordHasher().Hash("senha"),
                RefreshTokens =
                [
                    new RefreshToken
                    {
                        TokenHash = tokenService.HashRefreshToken(expiredToken),
                        ExpiraEm = DateTime.UtcNow.AddMinutes(-1)
                    }
                ]
            });
            await db.SaveChangesAsync();
        }

        using var request = RefreshRequest("refresh-expirada.localhost", expiredToken);
        (await _client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private AppDbContext CreateDbContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(_dbContainer.GetConnectionString()).Options);

    private static HttpRequestMessage LoginRequest(string host, string email, string password)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
        request.Headers.Host = host;
        request.Content = JsonContent.Create(new LoginRequest { Email = email, Senha = password });
        return request;
    }

    private static HttpRequestMessage RefreshRequest(string host, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Host = host;
        request.Content = JsonContent.Create(new RefreshTokenRequest
        {
            RefreshToken = refreshToken
        });
        return request;
    }

    private static HttpRequestMessage AuthorizedRequest(HttpMethod method, string path, string host, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Host = host;
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static Microsoft.Extensions.Configuration.IConfiguration TestConfiguration() =>
        new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "Velyra", ["Jwt:Audience"] = "Velyra.Api",
                ["Jwt:SigningKey"] = "Velyra-API-tests-only-signing-key-2026-10-12",
                ["Jwt:AccessTokenMinutes"] = "15", ["Jwt:RefreshTokenDays"] = "7"
            }).Build();
}
