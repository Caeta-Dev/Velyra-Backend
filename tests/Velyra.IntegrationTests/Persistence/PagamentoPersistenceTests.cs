using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Xunit;
using Velyra.Domain.Entities;
using Velyra.IntegrationTests.Database;

namespace Velyra.IntegrationTests.Persistence;

public class PagamentoPersistenceTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public PagamentoPersistenceTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task Pagamento_CriarAssociadoAoAluno_DevePersistirRelacionamento()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();

        // 1. Criar Plano
        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            Nome = "Plano Trimestral",
            Descricao = "Acesso de 3 meses",
            Valor = 299.90m,
            DuracaoMeses = 3,
            Ativo = true
        };
        context.Planos.Add(plano);

        // 2. Criar Aluno associado ao Plano
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Pedro Relacionamento",
            Email = "pedro@email.com",
            CPF = "98765432100",
            DataNascimento = new DateOnly(1990, 8, 20),
            Ativo = true,
            PlanoId = plano.Id
        };
        context.Alunos.Add(aluno);

        // 3. Criar Pagamento associado ao Aluno
        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Valor = 299.90m,
            DataPagamento = DateTime.UtcNow,
            Status = "Pago",
            MetodoPagamento = "Pix",
            DataVencimento = DateTime.UtcNow.AddDays(5),
            DataRegistro = DateTime.UtcNow,
            Acompanhamento = "Transação ID 12345"
        };
        context.Pagamentos.Add(pagamento);

        await context.SaveChangesAsync();

        // Assert
        await using var assertContext = _contextFactory.CreateContext();
        var alunoDoBanco = await assertContext.Alunos
            .Include(a => a.Plano)
            .Include(a => a.Pagamentos)
            .FirstOrDefaultAsync(a => a.Id == aluno.Id);

        alunoDoBanco.Should().NotBeNull();
        alunoDoBanco!.Plano.Should().NotBeNull();
        alunoDoBanco.Plano!.Nome.Should().Be("Plano Trimestral");
        alunoDoBanco.Pagamentos.Should().HaveCount(1);
        alunoDoBanco.Pagamentos.First().Status.Should().Be("Pago");
        alunoDoBanco.Pagamentos.First().MetodoPagamento.Should().Be("Pix");
        alunoDoBanco.Pagamentos.First().Acompanhamento.Should().Be("Transação ID 12345");
    }

    [Fact]
    public async Task Pagamento_DelecaoDePlanoComAlunos_DeveFalharPelaRestricao()
    {
        // Arrange
        await using var context = _contextFactory.CreateContext();
        
        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            Nome = "Plano Exclusivo",
            Descricao = "Plano a ser protegido contra exclusão",
            Valor = 500.00m,
            DuracaoMeses = 12,
            Ativo = true
        };
        context.Planos.Add(plano);

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Carlos Restrito",
            Email = "carlos@email.com",
            CPF = "11122233344",
            DataNascimento = new DateOnly(2000, 1, 1),
            Ativo = true,
            PlanoId = plano.Id
        };
        context.Alunos.Add(aluno);
        
        await context.SaveChangesAsync();

        // Act - Tentar excluir o Plano que possui um Aluno vinculado
        await using var deleteContext = _contextFactory.CreateContext();
        var planoParaDeletar = await deleteContext.Planos.FindAsync(plano.Id);
        
        planoParaDeletar.Should().NotBeNull();
        deleteContext.Planos.Remove(planoParaDeletar!);

        Func<Task> act = async () => await deleteContext.SaveChangesAsync();

        // Assert - Deve lançar DbUpdateException devido à restrição de FK (OnDelete: Restrict)
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
