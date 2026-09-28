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

        var retrieved = await assertRepository.GetByEmailAsync(usuario.Email);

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

        var retrieved = await assertRepository.GetByEmailAsync(usuario.Email);

        retrieved.Should().NotBeNull();
        retrieved!.RefreshTokens.Should().ContainSingle();
        retrieved.RefreshTokens.Single().TokenHash.Should().Be("refresh-token-hash");
    }

    [Fact]
    public async Task UsuarioRepository_Add_ShouldRejectDuplicateEmailAcrossTenants()
    {
        var email = $"duplicado-{Guid.NewGuid()}@velyra.test";

        await using (var context = _contextFactory.CreateContext())
        {
            var repository = new UsuarioRepository(context);

            await repository.AddAsync(new Usuario
            {
                Id = Guid.NewGuid(),
                TenantId = Guid.NewGuid(),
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
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Usuario Tenant B",
            Email = email,
            SenhaHash = "hash-b"
        });

        var act = async () => await duplicateRepository.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}