using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Velyra.Domain.Entities;
using Velyra.Persistence.Repositories;
using Velyra.IntegrationTests.Database;

namespace Velyra.IntegrationTests.Persistence;

public class PlanoRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public PlanoRepositoryTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task PlanoRepository_AddAndGetById_ShouldPersistAndRetrieveCorrectly()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new PlanoRepository(context);

        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            Nome = "Plano Teste Repo",
            Descricao = "Descricao Teste Repo",
            Valor = 99.90m,
            DuracaoMeses = 1,
            Ativo = true
        };

        // Act
        await repository.AddAsync(plano);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new PlanoRepository(assertContext);
        
        var retrieved = await assertRepository.GetByIdAsync(plano.Id);

        retrieved.Should().NotBeNull();
        retrieved!.Nome.Should().Be("Plano Teste Repo");
        retrieved.Valor.Should().Be(99.90m);
    }

    [Fact]
    public async Task PlanoRepository_GetAll_ShouldReturnAllPlans()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new PlanoRepository(context);

        var plano1 = new Plano { Id = Guid.NewGuid(), Nome = "Plano A", Valor = 10m };
        var plano2 = new Plano { Id = Guid.NewGuid(), Nome = "Plano B", Valor = 20m };

        await repository.AddAsync(plano1);
        await repository.AddAsync(plano2);
        await repository.SaveChangesAsync();

        // Act
        await using var actContext = _contextFactory.CreateContext();
        var actRepository = new PlanoRepository(actContext);
        var result = await actRepository.GetAllAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().Contain(p => p.Id == plano1.Id);
        result.Should().Contain(p => p.Id == plano2.Id);
    }

    [Fact]
    public async Task PlanoRepository_Update_ShouldModifyEntity()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new PlanoRepository(context);

        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            Nome = "Plano Original",
            Valor = 50m
        };
        await repository.AddAsync(plano);
        await repository.SaveChangesAsync();

        // Act
        plano.Nome = "Plano Modificado";
        repository.Update(plano);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new PlanoRepository(assertContext);
        var retrieved = await assertRepository.GetByIdAsync(plano.Id);

        retrieved.Should().NotBeNull();
        retrieved!.Nome.Should().Be("Plano Modificado");
    }

    [Fact]
    public async Task PlanoRepository_Delete_ShouldRemoveEntity()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new PlanoRepository(context);

        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            Nome = "Plano Deletar",
            Valor = 50m
        };
        await repository.AddAsync(plano);
        await repository.SaveChangesAsync();

        // Act
        repository.Delete(plano);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new PlanoRepository(assertContext);
        var retrieved = await assertRepository.GetByIdAsync(plano.Id);

        retrieved.Should().BeNull();
    }
}
