using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using Velyra.Domain.Entities;
using Velyra.Persistence.Repositories;
using Velyra.IntegrationTests.Database;

using Velyra.Domain.Interfaces;

namespace Velyra.IntegrationTests.Persistence;

public class TestTenantProvider : ITenantProvider
{
    public Guid TenantId { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public Guid GetTenantId() => TenantId;
}

public class AlunoRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;
    private readonly TestTenantProvider _tenantProvider;

    public AlunoRepositoryTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
        _tenantProvider = new TestTenantProvider();
    }

    [Fact]
    public async Task AlunoRepository_AddAndGetById_ShouldPersistAndRetrieveCorrectly()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new AlunoRepository(context, _tenantProvider);

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantProvider.TenantId,
            Nome = "Maria Repositorio",
            Email = "maria.repo@email.com",
            CPF = "12312312344",
            DataNascimento = new DateOnly(1998, 10, 12),
            Ativo = true,
            DataCadastro = DateTime.UtcNow
        };

        // Act
        await repository.AddAsync(aluno);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new AlunoRepository(assertContext, _tenantProvider);
        
        var retrieved = await assertRepository.GetByIdAsync(aluno.Id);

        retrieved.Should().NotBeNull();
        retrieved!.Nome.Should().Be("Maria Repositorio");
        retrieved.Email.Should().Be("maria.repo@email.com");
    }

    [Fact]
    public async Task AlunoRepository_GetByIdWithPlanoAndPagamentos_ShouldIncludeRelatedEntities()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var alunoId = Guid.NewGuid();
        var planoId = Guid.NewGuid();
        
        var plano = new Plano
        {
            Id = planoId,
            Nome = "Plano Repositorio",
            Valor = 150.00m,
            DuracaoMeses = 1,
            Ativo = true
        };
        context.Planos.Add(plano);

        var aluno = new Aluno
        {
            Id = alunoId,
            TenantId = _tenantProvider.TenantId,
            Nome = "Joao Relacionamento Repo",
            Email = "joao.rel.repo@email.com",
            CPF = "99988877766",
            DataNascimento = new DateOnly(1990, 1, 1),
            PlanoId = planoId
        };
        context.Alunos.Add(aluno);

        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = alunoId,
            Valor = 150.00m,
            Status = "Pendente",
            MetodoPagamento = "Cartao",
            DataPagamento = DateTime.UtcNow
        };
        context.Pagamentos.Add(pagamento);

        await context.SaveChangesAsync();

        // Act
        await using var actContext = _contextFactory.CreateContext();
        var repository = new AlunoRepository(actContext, _tenantProvider);
        var result = await repository.GetByIdWithPlanoAndPagamentosAsync(alunoId);

        // Assert
        result.Should().NotBeNull();
        result!.Plano.Should().NotBeNull();
        result.Plano!.Nome.Should().Be("Plano Repositorio");
        result.Pagamentos.Should().HaveCount(1);
        result.Pagamentos.First().Status.Should().Be("Pendente");
    }

    [Fact]
    public async Task AlunoRepository_Update_ShouldModifyEntityCorrectly()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new AlunoRepository(context, _tenantProvider);

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantProvider.TenantId,
            Nome = "Original Name",
            Email = "original@email.com",
            CPF = "77766655544",
            DataNascimento = new DateOnly(1985, 3, 22)
        };
        await repository.AddAsync(aluno);
        await repository.SaveChangesAsync();

        // Act
        aluno.Nome = "Updated Name";
        repository.Update(aluno);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new AlunoRepository(assertContext, _tenantProvider);
        var retrieved = await assertRepository.GetByIdAsync(aluno.Id);

        retrieved.Should().NotBeNull();
        retrieved!.Nome.Should().Be("Updated Name");
    }

    [Fact]
    public async Task AlunoRepository_Delete_ShouldRemoveEntity()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var repository = new AlunoRepository(context, _tenantProvider);

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantProvider.TenantId,
            Nome = "ToDelete",
            Email = "todelete@email.com",
            CPF = "00000000000",
            DataNascimento = new DateOnly(2000, 1, 1)
        };
        await repository.AddAsync(aluno);
        await repository.SaveChangesAsync();

        // Act
        repository.Delete(aluno);
        await repository.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var assertRepository = new AlunoRepository(assertContext, _tenantProvider);
        var retrieved = await assertRepository.GetByIdAsync(aluno.Id);

        retrieved.Should().BeNull();
    }
}
