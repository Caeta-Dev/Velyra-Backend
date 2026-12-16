using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.IntegrationTests.Database;
using Velyra.Persistence.Repositories;
using Xunit;

namespace Velyra.IntegrationTests.Persistence;

public class UsuarioRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public UsuarioRepositoryTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task UsuarioRepository_AddAndGetByEmail_ShouldPersistAndRetrieveCorrectly()
    {
        await using var context = _contextFactory.CreateContext();
        var repository = new UsuarioRepository(context);

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Usuario Teste",
            Email = $"usuario-{Guid.NewGuid()}@velyra.test",
            SenhaHash = "hash-teste",
            Ativo = true
        };

        await repository.AddAsync(usuario);
        await repository.SaveChangesAsync();

        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new UsuarioRepository(assertContext);

        var retrieved = await assertRepository.GetByEmailAsync(usuario.TenantId, usuario.Email);

        retrieved.Should().NotBeNull();
        retrieved!.Id.Should().Be(usuario.Id);
        retrieved.TenantId.Should().Be(usuario.TenantId);
        retrieved.Nome.Should().Be(usuario.Nome);
        retrieved.Email.Should().Be(usuario.Email);
    }

    [Fact]
    public async Task UsuarioRepository_GetByEmail_ShouldLoadRefreshTokens()
    {
        await using var context = _contextFactory.CreateContext();
        var repository = new UsuarioRepository(context);

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Usuario Refresh",
            Email = $"refresh-{Guid.NewGuid()}@velyra.test",
            SenhaHash = "hash-teste",
            RefreshTokens =
            [
                new RefreshToken
                {
                    Id = Guid.NewGuid(),
                    TokenHash = "refresh-token-hash",
                    ExpiraEm = DateTime.UtcNow.AddDays(7)
                }
            ]
        };

        await repository.AddAsync(usuario);
        await repository.SaveChangesAsync();

        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new UsuarioRepository(assertContext);

        var retrieved = await assertRepository.GetByEmailAsync(usuario.TenantId, usuario.Email);

        retrieved.Should().NotBeNull();
        retrieved!.RefreshTokens.Should().ContainSingle();
        retrieved.RefreshTokens.Single().TokenHash.Should().Be("refresh-token-hash");
    }

    [Fact]
    public async Task UsuarioRepository_Add_ShouldAllowSameEmailAcrossTenants()
    {
        var email = $"duplicado-{Guid.NewGuid()}@velyra.test";
        var tenantAId = Guid.NewGuid();
        var usuarioAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var usuarioBId = Guid.NewGuid();

        await using (var context = _contextFactory.CreateContext())
        {
            var repository = new UsuarioRepository(context);

            await repository.AddAsync(new Usuario
            {
                Id = usuarioAId,
                TenantId = tenantAId,
                Nome = "Usuario Tenant A",
                Email = email,
                SenhaHash = "hash-a"
            });

            await repository.SaveChangesAsync();
        }

        await using var duplicateContext = _contextFactory.CreateContext();
        var duplicateRepository = new UsuarioRepository(duplicateContext);

        await duplicateRepository.AddAsync(new Usuario
        {
            Id = usuarioBId,
            TenantId = tenantBId,
            Nome = "Usuario Tenant B",
            Email = email,
            SenhaHash = "hash-b"
        });

        await duplicateRepository.SaveChangesAsync();

        await using var readContext = _contextFactory.CreateContext();
        var readRepository = new UsuarioRepository(readContext);
        (await readRepository.GetByEmailAsync(tenantAId, email))!.Id.Should().Be(usuarioAId);
        (await readRepository.GetByEmailAsync(tenantBId, email))!.Id.Should().Be(usuarioBId);
    }

    [Fact]
    public async Task UsuarioRepository_Add_ShouldRejectDuplicateEmailWithinTenant()
    {
        var tenantId = Guid.NewGuid();
        var email = $"duplicado-{Guid.NewGuid()}@velyra.test";

        await using var context = _contextFactory.CreateContext();
        context.Usuarios.Add(new Usuario
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Nome = "Primeiro",
            Email = email, SenhaHash = "hash-a"
        });
        await context.SaveChangesAsync();

        await using var duplicateContext = _contextFactory.CreateContext();
        duplicateContext.Usuarios.Add(new Usuario
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Nome = "Segundo",
            Email = email, SenhaHash = "hash-b"
        });

        var act = async () => await duplicateContext.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task UsuarioRepository_Reads_ShouldNotReturnUserFromAnotherTenant()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Nome = "Privado",
            Email = $"privado-{Guid.NewGuid()}@velyra.test", SenhaHash = "hash"
        };

        await using var context = _contextFactory.CreateContext();
        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync();

        await using var readContext = _contextFactory.CreateContext();
        var repository = new UsuarioRepository(readContext);
        var outroTenant = Guid.NewGuid();

        (await repository.GetByEmailAsync(outroTenant, usuario.Email)).Should().BeNull();
        (await repository.GetByIdAsync(outroTenant, usuario.Id)).Should().BeNull();
        (await repository.GetByEmailAsync(usuario.TenantId, usuario.Email))!.Id.Should().Be(usuario.Id);
    }

    [Fact]
    public async Task GetByRefreshTokenHash_ShouldRespectTenantBoundary()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Usuario Refresh",
            Email = $"refresh-boundary-{Guid.NewGuid()}@velyra.test",
            SenhaHash = "hash",
            RefreshTokens =
            [
                new RefreshToken
                {
                    TokenHash = $"token-{Guid.NewGuid():N}",
                    ExpiraEm = DateTime.UtcNow.AddDays(1)
                }
            ]
        };
        var tokenHash = usuario.RefreshTokens.Single().TokenHash;

        await using var context = _contextFactory.CreateContext();
        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync();

        await using var readContext = _contextFactory.CreateContext();
        var repository = new UsuarioRepository(readContext);

        (await repository.GetByRefreshTokenHashAsync(usuario.TenantId, tokenHash))
            .Should().NotBeNull();
        (await repository.GetByRefreshTokenHashAsync(Guid.NewGuid(), tokenHash))
            .Should().BeNull();
    }
}
