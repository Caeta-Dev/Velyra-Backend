using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Xunit;
using Velyra.Domain.Entities;
using Velyra.IntegrationTests.Database;

namespace Velyra.IntegrationTests.Persistence;

public class AlunoPersistenceTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public AlunoPersistenceTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task Aluno_CriarEConsultar_DevePersistirDados()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "João Teste",
            Email = "joao@email.com",
            CPF = "12345678901",
            DataNascimento = new DateOnly(1995, 5, 15),
            Ativo = true,
            DataCadastro = DateTime.UtcNow
        };

        // Act
        context.Alunos.Add(aluno);
        await context.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var resultado = await assertContext.Alunos.FirstOrDefaultAsync(a => a.Id == aluno.Id);

        resultado.Should().NotBeNull();
        resultado!.Nome.Should().Be("João Teste");
        resultado.Email.Should().Be("joao@email.com");
        resultado.CPF.Should().Be("12345678901");
    }

    [Fact]
    public async Task Aluno_SemCamposObrigatorios_DeveLancarExcecao()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = null!, // Nome é obrigatório
            Email = "email@teste.com",
            CPF = "12345678901"
        };

        // Act
        context.Alunos.Add(aluno);
        Func<Task> act = async () => await context.SaveChangesAsync();

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Aluno_CpfExcedendoLimite_DeveLancarExcecao()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Maria Teste",
            Email = "maria@email.com",
            CPF = "123456789012345" // CPF tem MaxLength de 11 no AppDbContext
        };

        // Act
        context.Alunos.Add(aluno);
        Func<Task> act = async () => await context.SaveChangesAsync();

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
